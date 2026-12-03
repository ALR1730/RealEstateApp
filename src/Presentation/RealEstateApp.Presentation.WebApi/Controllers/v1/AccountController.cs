using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using RealEstateApp.Core.Application.DTOs.Account;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.ViewModels.Account;
using RealEstateApp.Core.Domain.Enums;
using RealEstateApp.Presentation.WebApi.Models.Requests;

namespace RealEstateApp.Presentation.WebApi.Controllers.v1
{
    public class AccountController : BaseApiController
    {
        public const string RefreshTokenCookieName = "realestate_refresh_token";
        private const string RefreshCookiePath = "/api/v1/account";

        private readonly IAccountService _accountService;
        private readonly IUserActivityService _userActivityService;
        private readonly IConfiguration? _configuration;

        public AccountController(
            IAccountService accountService,
            IUserActivityService userActivityService,
            IConfiguration? configuration = null)
        {
            _accountService = accountService;
            _userActivityService = userActivityService;
            _configuration = configuration;
        }

        /// <summary>
        /// Inicia sesión y genera el token de autenticación JWT Bearer de corta duración y cookie HttpOnly de refresh.
        /// </summary>
        [HttpPost("authenticate")]
        [EnableRateLimiting("AuthPolicy")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(AuthenticationResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> AuthenticateAsync([FromBody] AuthenticationRequest request)
        {
            var response = await _accountService.AuthenticateAsync(request);

            if (response.HasError)
            {
                return BadRequest(response);
            }

            if (!string.IsNullOrWhiteSpace(response.RefreshToken))
            {
                SetRefreshCookie(response.RefreshToken, response.RefreshTokenExpiresAt);
            }

            return Ok(response);
        }

        /// <summary>
        /// Rota el refresh token almacenado en cookie HttpOnly y emite un nuevo Access Token JWT.
        /// </summary>
        [HttpPost("refresh")]
        [AllowAnonymous]
        [EnableRateLimiting("AuthPolicy")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(AuthenticationResponse))]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> RefreshAsync()
        {
            var rawRefreshToken = ReadRefreshCookie();
            if (string.IsNullOrWhiteSpace(rawRefreshToken))
            {
                DeleteRefreshCookie();
                return Unauthorized(new { hasError = true, error = "Refresh token no presente." });
            }

            var response = await _accountService.RefreshTokenAsync(rawRefreshToken);
            if (response.HasError)
            {
                DeleteRefreshCookie();
                return Unauthorized(new { hasError = true, error = response.Error });
            }

            if (!string.IsNullOrWhiteSpace(response.RefreshToken))
            {
                SetRefreshCookie(response.RefreshToken, response.RefreshTokenExpiresAt);
            }

            return Ok(response);
        }

        /// <summary>
        /// Revoca la familia de refresh tokens activa y elimina la cookie HttpOnly de sesión.
        /// </summary>
        [HttpPost("revoke")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> RevokeAsync()
        {
            var rawRefreshToken = ReadRefreshCookie() ?? string.Empty;
            await _accountService.RevokeRefreshTokenAsync(rawRefreshToken, CurrentUserId);
            DeleteRefreshCookie();

            return Ok(new { success = true, message = "Sesión revocada exitosamente." });
        }

        /// <summary>
        /// Registra un nuevo usuario Cliente en la plataforma.
        /// </summary>
        [HttpPost("register-client")]
        [EnableRateLimiting("AuthPolicy")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(RegisterResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> RegisterClientAsync([FromBody] RegisterRequest request)
        {
            var origin = ResolveFrontendOrigin();
            var response = await _accountService.RegisterUserAsync(request, Roles.Client.ToString(), origin);

            if (response.HasError)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        /// <summary>
        /// Registra un nuevo usuario Agente Inmobiliario en la plataforma.
        /// </summary>
        [HttpPost("register-agent")]
        [EnableRateLimiting("AuthPolicy")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(RegisterResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> RegisterAgentAsync([FromBody] RegisterRequest request)
        {
            var origin = ResolveFrontendOrigin();
            var response = await _accountService.RegisterUserAsync(request, Roles.Agent.ToString(), origin);

            if (response.HasError)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        /// <summary>
        /// Registra un nuevo usuario Administrador en el sistema (Reservado para Administradores).
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpPost("register-admin")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(RegisterResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> RegisterAdminAsync([FromBody] RegisterRequest request)
        {
            var origin = ResolveFrontendOrigin();
            var response = await _accountService.RegisterUserAsync(request, Roles.Admin.ToString(), origin);

            if (response.HasError)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        /// <summary>
        /// Registra un nuevo usuario Desarrollador en el sistema para acceso a la API REST (Reservado para Administradores).
        /// </summary>
        [Authorize(Roles = "Admin")]
        [HttpPost("register-developer")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(RegisterResponse))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> RegisterDeveloperAsync([FromBody] RegisterRequest request)
        {
            var origin = ResolveFrontendOrigin();
            var response = await _accountService.RegisterUserAsync(request, Roles.Developer.ToString(), origin);

            if (response.HasError)
            {
                return BadRequest(response);
            }

            return Ok(response);
        }

        /// <summary>
        /// Confirma la cuenta de usuario vía token enviado por correo electrónico.
        /// </summary>
        [HttpGet("confirm-email")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ConfirmEmailAsync([FromQuery] string userId, [FromQuery] string token)
        {
            var result = await _accountService.ConfirmAccountAsync(userId, token);
            return Ok(new { message = result });
        }

        /// <summary>
        /// Obtiene los datos del perfil del usuario autenticado.
        /// </summary>
        [Authorize]
        [HttpGet("profile")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(EditProfileViewModel))]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetProfileAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var profile = await _accountService.GetProfileAsync(userId);
            if (profile == null)
            {
                return NotFound();
            }

            return Ok(profile);
        }

        /// <summary>
        /// Actualiza los datos del perfil del usuario autenticado.
        /// </summary>
        [Authorize]
        [HttpPut("profile")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(EditProfileViewModel))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> UpdateProfileAsync([FromForm] EditProfileFormRequest request)
        {
            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var model = request.ToViewModel(userId);
            var result = await _accountService.UpdateProfileAsync(model);

            if (result.HasError)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Solicita el restablecimiento de contraseña vía correo electrónico.
        /// </summary>
        [HttpPost("forgot-password")]
        [EnableRateLimiting("AuthPolicy")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> ForgotPasswordAsync([FromBody] ForgotPasswordRequest request)
        {
            var origin = ResolveFrontendOrigin();
            var result = await _accountService.ForgotPasswordAsync(request, origin);
            return Ok(new { message = result });
        }

        /// <summary>
        /// Restablece la contraseña utilizando el token enviado por correo.
        /// </summary>
        [HttpPost("reset-password")]
        [EnableRateLimiting("AuthPolicy")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ResetPasswordAsync([FromBody] ResetPasswordRequest request)
        {
            var result = await _accountService.ResetPasswordAsync(request);
            return Ok(new { message = result });
        }

        /// <summary>
        /// Cambia la contraseña del usuario actualmente autenticado.
        /// </summary>
        [Authorize]
        [HttpPost("change-password")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ChangePasswordAsync([FromBody] ChangePasswordViewModel model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            model.Id = userId;
            var result = await _accountService.ChangePasswordAsync(model);
            if (result.HasError)
            {
                return BadRequest(result);
            }

            return Ok(new { success = true, message = "Contraseña actualizada exitosamente." });
        }

        /// <summary>
        /// Obtiene el historial de actividad reciente del usuario autenticado.
        /// </summary>
        [Authorize]
        [HttpGet("activity")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetActivityAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var activities = await _userActivityService.GetRecentActivitiesAsync(userId, 50);
            return Ok(activities.Select(a => new { id = a.Id, description = a.Description, timestamp = a.CreatedAt.ToString("o"), type = a.Action }));
        }

        private string? ReadRefreshCookie()
        {
            if (HttpContext?.Request?.Cookies == null)
            {
                return null;
            }

            return HttpContext.Request.Cookies.TryGetValue(RefreshTokenCookieName, out var token)
                ? token
                : null;
        }

        private void SetRefreshCookie(string refreshToken, DateTime? expiresUtc)
        {
            if (HttpContext?.Response == null)
            {
                return;
            }

            HttpContext.Response.Cookies.Append(
                RefreshTokenCookieName,
                refreshToken,
                BuildRefreshCookieOptions(expiresUtc));
        }

        private void DeleteRefreshCookie()
        {
            if (HttpContext?.Response == null)
            {
                return;
            }

            HttpContext.Response.Cookies.Delete(RefreshTokenCookieName, BuildRefreshCookieOptions());
        }

        private CookieOptions BuildRefreshCookieOptions(DateTime? expiresUtc = null)
        {
            var isHttps = HttpContext?.Request?.IsHttps ?? false;
            var configuredSameSite = _configuration?["AuthCookie:SameSite"];

            SameSiteMode sameSite;
            if (!string.IsNullOrWhiteSpace(configuredSameSite) &&
                Enum.TryParse<SameSiteMode>(configuredSameSite, ignoreCase: true, out var parsedSameSite))
            {
                sameSite = parsedSameSite == SameSiteMode.None && !isHttps
                    ? SameSiteMode.Lax
                    : parsedSameSite;
            }
            else
            {
                sameSite = isHttps ? SameSiteMode.None : SameSiteMode.Lax;
            }

            var options = new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                Secure = isHttps,
                SameSite = sameSite,
                Path = RefreshCookiePath
            };

            if (expiresUtc.HasValue)
            {
                options.Expires = new DateTimeOffset(DateTime.SpecifyKind(expiresUtc.Value, DateTimeKind.Utc));
            }

            return options;
        }

        private string ResolveFrontendOrigin()
        {
            var configured = _configuration?["FRONTEND_URL"] ?? Environment.GetEnvironmentVariable("FRONTEND_URL");
            if (!string.IsNullOrWhiteSpace(configured) &&
                Uri.TryCreate(configured.Trim(), UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                return configured.Trim().TrimEnd('/');
            }

            return $"{Request.Scheme}://{Request.Host}";
        }
    }
}
