using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using RealEstateApp.Core.Application.DTOs.Account;
using RealEstateApp.Core.Application.DTOs.Dashboard;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.Settings;
using RealEstateApp.Core.Application.ViewModels.Account;
using RealEstateApp.Core.Domain.Entities;
using RealEstateApp.Core.Domain.Enums;
using RealEstateApp.Core.Domain.Exceptions;
using RealEstateApp.Infrastructure.Persistence.Contexts;
using RealEstateApp.Infrastructure.Persistence.Extensions;

namespace RealEstateApp.Infrastructure.Persistence.Services
{
    /// <summary>
    /// Servicio de gestión de cuentas de usuario basado en ASP.NET Core Identity y JWT.
    /// </summary>
    public class AccountService : IAccountService
    {
        private const int DefaultJwtMinutes = 15;
        private const int DefaultRefreshTokenDays = 7;
        private const int RefreshTokenByteLength = 64;

        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IEmailService _emailService;
        private readonly IFileStorageService _fileStorageService;
        private readonly ApplicationDbContext _dbContext;
        private readonly JWTSettings _jwtSettings;
        private readonly ILogger<AccountService> _logger;

        public AccountService(
            UserManager<IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IEmailService emailService,
            IFileStorageService fileStorageService,
            ApplicationDbContext dbContext,
            IOptions<JWTSettings> jwtSettings,
            ILogger<AccountService>? logger = null)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _emailService = emailService;
            _fileStorageService = fileStorageService;
            _dbContext = dbContext;
            _jwtSettings = jwtSettings.Value;
            _logger = logger ?? NullLogger<AccountService>.Instance;
        }

        public static string ComputeTokenHash(string rawToken)
        {
            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken ?? string.Empty));
            return Convert.ToHexStringLower(hashBytes);
        }

        public async Task<AuthenticationResponse> AuthenticateAsync(AuthenticationRequest request)
        {
            var response = new AuthenticationResponse();

            var user = await _userManager.FindByEmailAsync(request.Email)
                       ?? await _userManager.FindByNameAsync(request.Email);

            if (user == null)
            {
                response.HasError = true;
                response.Error = $"No se encontró ninguna cuenta registrada con el correo/usuario: '{request.Email}'";
                return response;
            }

            var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
            if (!passwordValid)
            {
                response.HasError = true;
                response.Error = "Credenciales incorrectas para el usuario especificado";
                return response;
            }

            if (!user.EmailConfirmed)
            {
                response.HasError = true;
                response.Error = $"La cuenta para '{request.Email}' no ha sido confirmada por correo electrónico";
                return response;
            }

            if (!user.IsActiveUser())
            {
                response.HasError = true;
                response.Error = $"La cuenta '{request.Email}' se encuentra inactivada o bloqueada por el administrador";
                return response;
            }

            var utcNow = DateTime.UtcNow;
            var familyId = Guid.NewGuid().ToString("N");
            var (rawRefreshToken, refreshEntity) = CreateRefreshTokenEntity(user.Id, familyId, utcNow);

            _dbContext.RefreshTokens.Add(refreshEntity);
            await _dbContext.SaveChangesAsync();

            return await BuildSuccessAuthResponseAsync(user, rawRefreshToken, refreshEntity.ExpiresAt);
        }

        public async Task<AuthenticationResponse> RefreshTokenAsync(string rawRefreshToken)
        {
            if (string.IsNullOrWhiteSpace(rawRefreshToken))
            {
                return CreateErrorAuthResponse("Refresh token inválido o ausente.");
            }

            var tokenHash = ComputeTokenHash(rawRefreshToken);
            var existing = await _dbContext.RefreshTokens
                .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash);

            if (existing == null)
            {
                return CreateErrorAuthResponse("Refresh token inválido.");
            }

            var utcNow = DateTime.UtcNow;

            if (existing.IsRevoked)
            {
                await RevokeFamilyTokensAsync(existing.FamilyId, utcNow);
                await _dbContext.SaveChangesAsync();

                _logger.LogWarning(
                    "Detección de reutilización de refresh token revocado. FamilyId: {FamilyId}, UserId: {UserId}",
                    existing.FamilyId,
                    existing.UserId);

                return CreateErrorAuthResponse(
                    "Refresh token reutilizado o revocado. Sesión terminada por seguridad.",
                    reuseDetected: true);
            }

            if (existing.IsExpired(utcNow))
            {
                return CreateErrorAuthResponse("El refresh token ha expirado.");
            }

            var user = await _userManager.FindByIdAsync(existing.UserId);
            if (user == null || !user.EmailConfirmed || !user.IsActiveUser())
            {
                await RevokeFamilyTokensAsync(existing.FamilyId, utcNow);
                await _dbContext.SaveChangesAsync();
                return CreateErrorAuthResponse("La cuenta asociada no está activa o no existe.");
            }

            var (newRawRefreshToken, newRefreshEntity) = CreateRefreshTokenEntity(user.Id, existing.FamilyId, utcNow);
            existing.Revoke(utcNow, newRefreshEntity.TokenHash);

            _dbContext.RefreshTokens.Add(newRefreshEntity);
            await _dbContext.SaveChangesAsync();

            return await BuildSuccessAuthResponseAsync(user, newRawRefreshToken, newRefreshEntity.ExpiresAt);
        }

        public async Task<bool> RevokeRefreshTokenAsync(string rawRefreshToken, string? userId = null)
        {
            var utcNow = DateTime.UtcNow;

            if (!string.IsNullOrWhiteSpace(rawRefreshToken))
            {
                var tokenHash = ComputeTokenHash(rawRefreshToken);
                var existing = await _dbContext.RefreshTokens
                    .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash);

                if (existing == null || (!string.IsNullOrWhiteSpace(userId) && existing.UserId != userId))
                {
                    return false;
                }

                await RevokeFamilyTokensAsync(existing.FamilyId, utcNow);
                await _dbContext.SaveChangesAsync();
                return true;
            }

            if (!string.IsNullOrWhiteSpace(userId))
            {
                await RevokeAllUserTokensAsync(userId, utcNow);
                await _dbContext.SaveChangesAsync();
                return true;
            }

            return false;
        }

        public async Task<RegisterResponse> RegisterBasicUserAsync(RegisterRequest request)
        {
            return await RegisterUserAsync(request, Roles.Client.ToString());
        }

        public async Task<RegisterResponse> RegisterUserAsync(RegisterRequest request, string role, string? origin = null, string? route = null)
        {
            var response = new RegisterResponse();

            var userWithSameEmail = await _userManager.FindByEmailAsync(request.Email);
            if (userWithSameEmail != null)
            {
                response.HasError = true;
                response.Error = $"El correo electrónico '{request.Email}' ya está registrado";
                return response;
            }

            var userWithSameUsername = await _userManager.FindByNameAsync(request.UserName);
            if (userWithSameUsername != null)
            {
                response.HasError = true;
                response.Error = $"El nombre de usuario '{request.UserName}' ya está en uso";
                return response;
            }

            var user = new IdentityUser
            {
                Email = request.Email,
                UserName = request.UserName,
                PhoneNumber = request.Phone,
                EmailConfirmed = role == Roles.Admin.ToString() || role == Roles.Developer.ToString() // Admins y Developers nacen confirmados o según flujo
            };

            // Para clientes o agentes no autorizados por defecto, requieren confirmación o activación
            if (role == Roles.Client.ToString())
            {
                user.EmailConfirmed = false;
            }
            else if (role == Roles.Agent.ToString())
            {
                user.EmailConfirmed = true; // Email verificado, pero inactivo por lockout hasta aprobación admin
                user.LockoutEnabled = true;
                user.LockoutEnd = DateTimeOffset.MaxValue; // Inactivo por defecto
            }

            var result = await _userManager.CreateAsync(user, request.Password);

            if (!result.Succeeded)
            {
                response.HasError = true;
                response.Error = string.Join(", ", result.Errors.Select(e => e.Description));
                return response;
            }

            // Asignar rol
            if (await _roleManager.RoleExistsAsync(role))
            {
                await _userManager.AddToRoleAsync(user, role);
            }

            if (!string.IsNullOrWhiteSpace(request.FirstName))
            {
                await _userManager.AddClaimAsync(user, new System.Security.Claims.Claim("FirstName", request.FirstName));
            }
            if (!string.IsNullOrWhiteSpace(request.LastName))
            {
                await _userManager.AddClaimAsync(user, new System.Security.Claims.Claim("LastName", request.LastName));
            }

            // Enviar correo de activación si corresponde
            if (role == Roles.Client.ToString() && !string.IsNullOrWhiteSpace(origin))
            {
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                var targetRoute = !string.IsNullOrWhiteSpace(route)
                    ? route
                    : (origin.Contains("api", StringComparison.OrdinalIgnoreCase)
                        ? "api/v1/account/confirm-email"
                        : "confirm-email");
                var verificationUri = $"{origin}/{targetRoute}?userId={user.Id}&token={encodedToken}";

                await _emailService.SendAsync(
                    user.Email,
                    "Activación de Cuenta - RealEstateApp",
                    $"Por favor confirme su cuenta haciendo clic en el siguiente enlace: <a href='{verificationUri}'>Activar Cuenta</a>"
                );
            }

            response.Id = user.Id;
            response.UserName = user.UserName;
            response.Email = user.Email;
            response.HasError = false;

            return response;
        }

        public async Task<string> ConfirmAccountAsync(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                throw new NotFoundException("No existe ningún usuario registrado con este ID");
            }

            var decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            var result = await _userManager.ConfirmEmailAsync(user, decodedToken);

            if (!result.Succeeded)
            {
                var reason = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new ValidationException($"Error al confirmar la cuenta para {user.Email}: {reason}");
            }

            return $"Cuenta confirmada exitosamente para {user.Email}. Ya puede iniciar sesión.";
        }

        public async Task ChangeUserStatusAsync(string userId, bool isActive)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                throw new NotFoundException($"No se encontró el usuario con ID '{userId}'");
            }

            if (isActive)
            {
                user.LockoutEnd = null;
                user.LockoutEnabled = false;
            }
            else
            {
                user.LockoutEnabled = true;
                user.LockoutEnd = DateTimeOffset.MaxValue;
            }

            await _userManager.UpdateAsync(user);
        }

        public Task SignOutAsync()
        {
            return Task.CompletedTask;
        }

        public async Task<EditProfileViewModel?> GetProfileAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return null;

            var claims = await _userManager.GetClaimsAsync(user);
            var firstNameClaim = claims.FirstOrDefault(c => c.Type == "FirstName")?.Value ?? user.UserName ?? string.Empty;
            var lastNameClaim = claims.FirstOrDefault(c => c.Type == "LastName")?.Value ?? string.Empty;
            var profilePictureClaim = claims.FirstOrDefault(c => c.Type == "ProfilePicture")?.Value ?? string.Empty;

            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? string.Empty;

            return new EditProfileViewModel
            {
                Id = user.Id,
                FirstName = firstNameClaim,
                LastName = lastNameClaim,
                Email = user.Email ?? string.Empty,
                UserName = user.UserName ?? string.Empty,
                Phone = user.PhoneNumber,
                ProfilePictureUrl = profilePictureClaim,
                Role = role
            };
        }

        public async Task<EditProfileViewModel> UpdateProfileAsync(EditProfileViewModel model)
        {
            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null)
            {
                model.HasError = true;
                model.ErrorMessage = "El usuario especificado no existe.";
                return model;
            }

            // 1. Cambio opcional de contraseña
            if (!string.IsNullOrWhiteSpace(model.NewPassword))
            {
                if (string.IsNullOrWhiteSpace(model.CurrentPassword))
                {
                    model.HasError = true;
                    model.ErrorMessage = "Debe ingresar su contraseña actual para poder establecer una nueva contraseña.";
                    return model;
                }

                var changePasswordResult = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
                if (!changePasswordResult.Succeeded)
                {
                    model.HasError = true;
                    model.ErrorMessage = string.Join(", ", changePasswordResult.Errors.Select(e => e.Description));
                    return model;
                }
            }

            // 2. Carga y actualización de foto de perfil
            if (model.ProfilePictureFile != null && model.ProfilePictureFile.Length > 0)
            {
                var existingClaims = await _userManager.GetClaimsAsync(user);
                var oldPicture = existingClaims.FirstOrDefault(c => c.Type == "ProfilePicture")?.Value;
                if (!string.IsNullOrEmpty(oldPicture))
                {
                    await _fileStorageService.DeleteFileAsync(oldPicture, "profiles");
                }

                using var stream = model.ProfilePictureFile.Content;
                model.ProfilePictureUrl = await _fileStorageService.UploadFileAsync(stream, model.ProfilePictureFile.FileName, "profiles");
            }

            // 3. Actualizar propiedades principales de IdentityUser
            user.Email = model.Email;
            user.UserName = model.UserName;
            user.PhoneNumber = model.Phone;

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                model.HasError = true;
                model.ErrorMessage = string.Join(", ", updateResult.Errors.Select(e => e.Description));
                return model;
            }

            // 4. Actualizar o agregar Claims
            var currentClaims = await _userManager.GetClaimsAsync(user);
            await UpdateUserClaim(user, currentClaims, "FirstName", model.FirstName);
            await UpdateUserClaim(user, currentClaims, "LastName", model.LastName);
            if (!string.IsNullOrEmpty(model.ProfilePictureUrl))
            {
                await UpdateUserClaim(user, currentClaims, "ProfilePicture", model.ProfilePictureUrl);
            }

            model.HasError = false;
            return model;
        }

        private async Task UpdateUserClaim(IdentityUser user, IList<Claim> existingClaims, string claimType, string value)
        {
            var existingClaim = existingClaims.FirstOrDefault(c => c.Type == claimType);
            if (existingClaim != null)
            {
                await _userManager.ReplaceClaimAsync(user, existingClaim, new Claim(claimType, value));
            }
            else
            {
                await _userManager.AddClaimAsync(user, new Claim(claimType, value));
            }
        }

        private async Task<JwtSecurityToken> GenerateJwtTokenAsync(IdentityUser user)
        {
            var userRoles = await _userManager.GetRolesAsync(user);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.UserName ?? user.Email ?? string.Empty),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
                new Claim(ClaimTypes.Email, user.Email ?? string.Empty)
            };

            foreach (var role in userRoles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var symmetricSecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Key));
            var signingCredentials = new SigningCredentials(symmetricSecurityKey, SecurityAlgorithms.HmacSha256);

            var durationMinutes = _jwtSettings.DurationInMinutes > 0
                ? _jwtSettings.DurationInMinutes
                : DefaultJwtMinutes;

            var issuedAt = DateTime.UtcNow;
            var jwtToken = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                notBefore: issuedAt,
                expires: issuedAt.AddMinutes(durationMinutes),
                signingCredentials: signingCredentials
            );

            return jwtToken;
        }

        private (string RawToken, RefreshToken Entity) CreateRefreshTokenEntity(
            string userId,
            string familyId,
            DateTime utcNow)
        {
            var rawToken = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(RefreshTokenByteLength));
            var expirationDays = _jwtSettings.RefreshTokenExpirationDays > 0
                ? _jwtSettings.RefreshTokenExpirationDays
                : DefaultRefreshTokenDays;

            var entity = new RefreshToken
            {
                UserId = userId,
                TokenHash = ComputeTokenHash(rawToken),
                FamilyId = familyId,
                CreatedAt = utcNow,
                ExpiresAt = utcNow.AddDays(expirationDays)
            };

            return (rawToken, entity);
        }

        private async Task<AuthenticationResponse> BuildSuccessAuthResponseAsync(
            IdentityUser user,
            string rawRefreshToken,
            DateTime refreshExpiresAt)
        {
            var rolesList = await _userManager.GetRolesAsync(user);
            var jwtToken = await GenerateJwtTokenAsync(user);

            return new AuthenticationResponse
            {
                Id = user.Id,
                UserName = user.UserName ?? string.Empty,
                Email = user.Email ?? string.Empty,
                Roles = rolesList.ToList(),
                IsVerified = user.EmailConfirmed,
                JWToken = new JwtSecurityTokenHandler().WriteToken(jwtToken),
                RefreshToken = rawRefreshToken,
                RefreshTokenExpiresAt = refreshExpiresAt,
                HasError = false
            };
        }

        private static AuthenticationResponse CreateErrorAuthResponse(string error, bool reuseDetected = false) =>
            new()
            {
                HasError = true,
                Error = error,
                RefreshTokenReuseDetected = reuseDetected
            };

        private async Task RevokeFamilyTokensAsync(string familyId, DateTime utcNow)
        {
            var activeFamilyTokens = await _dbContext.RefreshTokens
                .Where(rt => rt.FamilyId == familyId && rt.RevokedAt == null)
                .ToListAsync();

            foreach (var token in activeFamilyTokens)
            {
                token.Revoke(utcNow);
            }
        }

        private async Task RevokeAllUserTokensAsync(string userId, DateTime utcNow)
        {
            var activeUserTokens = await _dbContext.RefreshTokens
                .Where(rt => rt.UserId == userId && rt.RevokedAt == null)
                .ToListAsync();

            foreach (var token in activeUserTokens)
            {
                token.Revoke(utcNow);
            }
        }

        public async Task<List<AccountUserDto>> GetUsersInRoleAsync(string roleName)
        {
            var users = await _userManager.GetUsersInRoleAsync(roleName);
            var userDtos = new List<AccountUserDto>();

            foreach (var user in users)
            {
                var isActive = user.IsActiveUser();
                var roles = await _userManager.GetRolesAsync(user);
                var claims = await _userManager.GetClaimsAsync(user);

                var firstNameClaim = claims.FirstOrDefault(c => c.Type == "FirstName")?.Value;
                var lastNameClaim = claims.FirstOrDefault(c => c.Type == "LastName")?.Value;
                var profilePictureClaim = claims.FirstOrDefault(c => c.Type == "ProfilePicture")?.Value;

                userDtos.Add(new AccountUserDto
                {
                    Id = user.Id,
                    UserName = user.UserName ?? string.Empty,
                    FirstName = !string.IsNullOrWhiteSpace(firstNameClaim) ? firstNameClaim : (user.UserName ?? string.Empty),
                    LastName = lastNameClaim ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    PhoneNumber = user.PhoneNumber,
                    ProfilePictureUrl = profilePictureClaim,
                    IsActive = isActive,
                    Roles = roles.ToList()
                });
            }

            return userDtos;
        }

        public async Task<AccountUserDto?> GetUserByIdAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return null;

            var isActive = user.IsActiveUser();
            var roles = await _userManager.GetRolesAsync(user);
            var claims = await _userManager.GetClaimsAsync(user);

            var firstNameClaim = claims.FirstOrDefault(c => c.Type == "FirstName")?.Value;
            var lastNameClaim = claims.FirstOrDefault(c => c.Type == "LastName")?.Value;
            var profilePictureClaim = claims.FirstOrDefault(c => c.Type == "ProfilePicture")?.Value;

            return new AccountUserDto
            {
                Id = user.Id,
                UserName = user.UserName ?? string.Empty,
                FirstName = !string.IsNullOrWhiteSpace(firstNameClaim) ? firstNameClaim : (user.UserName ?? string.Empty),
                LastName = lastNameClaim ?? string.Empty,
                Email = user.Email ?? string.Empty,
                PhoneNumber = user.PhoneNumber,
                ProfilePictureUrl = profilePictureClaim,
                IsActive = isActive,
                Roles = roles.ToList()
            };
        }

        public async Task<Dictionary<string, AccountUserDto>> GetUsersByIdsAsync(IEnumerable<string> ids)
        {
            var distinctIds = ids.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
            var result = new Dictionary<string, AccountUserDto>();

            if (!distinctIds.Any()) return result;

            var users = await _userManager.Users
                .Where(u => distinctIds.Contains(u.Id))
                .AsNoTracking()
                .ToListAsync();

            var claims = await _dbContext.UserClaims
                .Where(c => distinctIds.Contains(c.UserId))
                .AsNoTracking()
                .ToListAsync();

            var claimsGrouped = claims
                .GroupBy(c => c.UserId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var user in users)
            {
                var isActive = user.IsActiveUser();
                claimsGrouped.TryGetValue(user.Id, out var userClaims);

                var firstNameClaim = userClaims?.FirstOrDefault(c => c.ClaimType == "FirstName")?.ClaimValue;
                var lastNameClaim = userClaims?.FirstOrDefault(c => c.ClaimType == "LastName")?.ClaimValue;
                var profilePictureClaim = userClaims?.FirstOrDefault(c => c.ClaimType == "ProfilePicture")?.ClaimValue;

                result[user.Id] = new AccountUserDto
                {
                    Id = user.Id,
                    UserName = user.UserName ?? string.Empty,
                    FirstName = !string.IsNullOrWhiteSpace(firstNameClaim) ? firstNameClaim : (user.UserName ?? string.Empty),
                    LastName = lastNameClaim ?? string.Empty,
                    Email = user.Email ?? string.Empty,
                    PhoneNumber = user.PhoneNumber,
                    ProfilePictureUrl = profilePictureClaim,
                    IsActive = isActive
                };
            }

            return result;
        }

        public async Task DeleteUserAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                throw new NotFoundException($"El usuario con ID '{userId}' no existe");
            }

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                throw new ValidationException($"Error al eliminar el usuario: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }

        public async Task<string> ForgotPasswordAsync(ForgotPasswordRequest request, string? origin = null)
        {
            const string genericMessage = "Si el correo proporcionado está registrado, recibirá un enlace con las instrucciones para restablecer su contraseña.";
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
            {
                return genericMessage;
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var resetPath = origin?.Contains("5080") == true ? "/Account/ResetPassword" : "/reset-password";
            var resetUrl = !string.IsNullOrWhiteSpace(origin)
                ? $"{origin}{resetPath}?email={Uri.EscapeDataString(user.Email ?? string.Empty)}&token={encodedToken}"
                : $"token={encodedToken}";

            await _emailService.SendAsync(
                user.Email!,
                "Restablecer Contraseña - RealEstateApp",
                $"Para restablecer su contraseña, haga clic en el siguiente enlace: <a href='{resetUrl}'>Restablecer Contraseña</a>. Si no solicitó este cambio, ignore este mensaje."
            );

            return genericMessage;
        }

        public async Task<string> ResetPasswordAsync(ResetPasswordRequest request)
        {
            const string invalidResetMessage = "No se pudo restablecer la contraseña. Verifique los datos y que el enlace no haya expirado.";

            if (request.NewPassword != request.ConfirmPassword)
            {
                throw new ValidationException("Las contraseñas no coinciden.");
            }

            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
            {
                throw new ValidationException(invalidResetMessage);
            }

            try
            {
                var decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));
                var result = await _userManager.ResetPasswordAsync(user, decodedToken, request.NewPassword);
                if (result.Succeeded)
                {
                    await RevokeAllUserTokensAsync(user.Id, DateTime.UtcNow);
                    await _dbContext.SaveChangesAsync();
                    return "Contraseña restablecida exitosamente. Ya puede iniciar sesión con su nueva contraseña.";
                }

                throw new ValidationException(invalidResetMessage);
            }
            catch (ValidationException)
            {
                throw;
            }
            catch (Exception)
            {
                throw new ValidationException(invalidResetMessage);
            }
        }

        public async Task<ChangePasswordViewModel> ChangePasswordAsync(ChangePasswordViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Id))
            {
                model.HasError = true;
                model.ErrorMessage = "El ID del usuario es requerido.";
                return model;
            }

            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null)
            {
                model.HasError = true;
                model.ErrorMessage = "El usuario especificado no existe.";
                return model;
            }

            if (string.IsNullOrWhiteSpace(model.CurrentPassword))
            {
                model.HasError = true;
                model.ErrorMessage = "Debe ingresar su contraseña actual.";
                return model;
            }

            if (string.IsNullOrWhiteSpace(model.NewPassword))
            {
                model.HasError = true;
                model.ErrorMessage = "Debe ingresar la nueva contraseña.";
                return model;
            }

            if (model.NewPassword != model.ConfirmPassword)
            {
                model.HasError = true;
                model.ErrorMessage = "La confirmación de la contraseña no coincide.";
                return model;
            }

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                model.HasError = true;
                model.ErrorMessage = string.Join(", ", result.Errors.Select(e => e.Description));
                return model;
            }

            await RevokeAllUserTokensAsync(user.Id, DateTime.UtcNow);
            await _dbContext.SaveChangesAsync();

            model.HasError = false;
            return model;
        }

        /// <summary>
        /// Obtiene métricas consolidadas de usuarios por rol para el Dashboard.
        /// Evita la carga de Claims, perfiles o entidades completas en memoria.
        /// </summary>
        public async Task<UserDashboardMetricsDto> GetUserDashboardMetricsAsync()
        {
            var agents = await _userManager.GetUsersInRoleAsync(Roles.Agent.ToString());
            var activeAgents = agents.Count(a => a.IsActiveUser());
            var inactiveAgents = agents.Count - activeAgents;

            var clients = await _userManager.GetUsersInRoleAsync(Roles.Client.ToString());
            var developers = await _userManager.GetUsersInRoleAsync(Roles.Developer.ToString());

            return new UserDashboardMetricsDto
            {
                TotalActiveAgents = activeAgents,
                TotalInactiveAgents = inactiveAgents,
                TotalClients = clients.Count,
                TotalDevelopers = developers.Count
            };
        }
    }
}
