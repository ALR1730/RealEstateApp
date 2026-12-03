using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using RealEstateApp.Core.Application.DTOs.Account;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.Settings;
using RealEstateApp.Core.Domain.Entities;
using RealEstateApp.Core.Domain.Enums;
using RealEstateApp.Infrastructure.Persistence.Contexts;
using RealEstateApp.Infrastructure.Persistence.Services;
using Xunit;

namespace RealEstateApp.UnitTests.Services
{
    /// <summary>
    /// Pruebas TDD (Fase Red) y sociales (Anti-Mockitis) para el sub-bloque 2.1:
    /// JWT corto (15 min) + Refresh Token Rotation con detección de reutilización de familia.
    /// </summary>
    public class RefreshTokenRotationTests : IDisposable
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly Mock<IEmailService> _emailServiceMock;
        private readonly Mock<IFileStorageService> _fileStorageServiceMock;
        private readonly InMemoryTestLogger<AccountService> _logger;
        private readonly JWTSettings _jwtSettings;
        private readonly AccountService _sut;

        public RefreshTokenRotationTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _dbContext = new ApplicationDbContext(options);

            var lookupNormalizer = new UpperInvariantLookupNormalizer();
            var errorDescriber = new IdentityErrorDescriber();

            _userManager = new UserManager<IdentityUser>(
                new UserStore<IdentityUser>(_dbContext),
                Options.Create(new IdentityOptions()),
                new PasswordHasher<IdentityUser>(),
                new IUserValidator<IdentityUser>[] { new UserValidator<IdentityUser>() },
                new IPasswordValidator<IdentityUser>[] { new PasswordValidator<IdentityUser>() },
                lookupNormalizer,
                errorDescriber,
                null!,
                NullLogger<UserManager<IdentityUser>>.Instance);

            _roleManager = new RoleManager<IdentityRole>(
                new RoleStore<IdentityRole>(_dbContext),
                new IRoleValidator<IdentityRole>[] { new RoleValidator<IdentityRole>() },
                lookupNormalizer,
                errorDescriber,
                NullLogger<RoleManager<IdentityRole>>.Instance);

            _emailServiceMock = new Mock<IEmailService>();
            _fileStorageServiceMock = new Mock<IFileStorageService>();
            _logger = new InMemoryTestLogger<AccountService>();

            _jwtSettings = new JWTSettings
            {
                Key = "SuperSecretTestSigningKeyAtLeast32CharactersLong!",
                Issuer = "RealEstateApp.TestIssuer",
                Audience = "RealEstateApp.TestAudience"
            };

            _sut = new AccountService(
                _userManager,
                _roleManager,
                _emailServiceMock.Object,
                _fileStorageServiceMock.Object,
                _dbContext,
                Options.Create(_jwtSettings),
                _logger);
        }

        private async Task<IdentityUser> SeedActiveUserAsync(
            string email = "client@realestate.test",
            string userName = "clienttest",
            string password = "Password123!",
            bool emailConfirmed = true,
            bool lockedOut = false)
        {
            var roleName = Roles.Client.ToString();
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                await _roleManager.CreateAsync(new IdentityRole(roleName));
            }

            var user = new IdentityUser
            {
                UserName = userName,
                Email = email,
                EmailConfirmed = emailConfirmed,
                LockoutEnabled = lockedOut,
                LockoutEnd = lockedOut ? DateTimeOffset.UtcNow.AddDays(30) : null
            };

            var createResult = await _userManager.CreateAsync(user, password);
            createResult.Succeeded.Should().BeTrue();

            var roleResult = await _userManager.AddToRoleAsync(user, roleName);
            roleResult.Succeeded.Should().BeTrue();

            return user;
        }

        [Fact]
        public void JWTSettings_Defaults_ShouldBe15MinutesAnd7RefreshDays()
        {
            // Arrange & Act
            var settings = new JWTSettings();

            // Assert
            settings.DurationInMinutes.Should().Be(15);
            settings.RefreshTokenExpirationDays.Should().Be(7);
        }

        [Fact]
        public void RefreshTokenEntity_StateHelpers_ShouldRespectExpirationBoundaryAndRevoke()
        {
            // Arrange
            var now = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
            var token = new RefreshToken
            {
                UserId = "user-1",
                TokenHash = new string('a', 64),
                FamilyId = Guid.NewGuid().ToString("N"),
                CreatedAt = now.AddMinutes(-5),
                ExpiresAt = now.AddDays(7)
            };

            // Assert - Token activo antes de expirar
            token.IsRevoked.Should().BeFalse();
            token.IsExpired(now).Should().BeFalse();
            token.IsActive(now).Should().BeTrue();

            // Assert - Límite exacto de expiración (utcNow >= ExpiresAt)
            token.IsExpired(token.ExpiresAt).Should().BeTrue();
            token.IsActive(token.ExpiresAt).Should().BeFalse();

            // Act - Revocación por rotación
            var replacementHash = new string('b', 64);
            token.Revoke(now, replacementHash);

            // Assert
            token.IsRevoked.Should().BeTrue();
            token.RevokedAt.Should().Be(now);
            token.ReplacedByTokenHash.Should().Be(replacementHash);
            token.IsActive(now).Should().BeFalse();
        }

        [Fact]
        public void ComputeTokenHash_ShouldReturn64CharLowercaseSha256Hex()
        {
            // Arrange
            const string rawToken = "sample-opaque-refresh-token-value";

            // Act
            var hash1 = AccountService.ComputeTokenHash(rawToken);
            var hash2 = AccountService.ComputeTokenHash(rawToken);
            var otherHash = AccountService.ComputeTokenHash("different-raw-token");

            // Assert
            hash1.Should().NotBeNullOrWhiteSpace();
            hash1.Should().NotBe(rawToken);
            hash1.Length.Should().Be(64);
            Regex.IsMatch(hash1, "^[0-9a-f]{64}$").Should().BeTrue();
            hash1.Should().Be(hash2);
            hash1.Should().NotBe(otherHash);
        }

        [Fact]
        public void Constructor_ShouldRemainBackwardCompatibleWithoutOptionalLogger()
        {
            // Act
            var service = new AccountService(
                _userManager,
                _roleManager,
                _emailServiceMock.Object,
                _fileStorageServiceMock.Object,
                _dbContext,
                Options.Create(_jwtSettings));

            // Assert
            service.Should().NotBeNull();
        }

        [Fact]
        public async Task AuthenticateAsync_ValidUser_ShouldIssue15MinJwtAndPersistHashedRefreshToken()
        {
            // Arrange
            const string password = "Password123!";
            var user = await SeedActiveUserAsync(password: password);

            // Act
            var response = await _sut.AuthenticateAsync(new AuthenticationRequest
            {
                Email = user.Email!,
                Password = password
            });

            // Assert - Respuesta y duración del JWT (15 minutos)
            response.HasError.Should().BeFalse();
            response.JWToken.Should().NotBeNullOrWhiteSpace();
            response.RefreshToken.Should().NotBeNullOrWhiteSpace();
            response.RefreshTokenExpiresAt.Should().NotBeNull();
            response.RefreshTokenExpiresAt!.Value.Should().BeCloseTo(
                DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays),
                TimeSpan.FromMinutes(1));
            response.RefreshTokenReuseDetected.Should().BeFalse();

            var parsedJwt = new JwtSecurityTokenHandler().ReadJwtToken(response.JWToken);
            (parsedJwt.ValidTo - parsedJwt.ValidFrom).TotalMinutes.Should().BeApproximately(15, 0.5);

            // Assert - Estado real persistido en BD (hash, nunca texto plano)
            var tokensInDb = await _dbContext.Set<RefreshToken>()
                .Where(rt => rt.UserId == user.Id)
                .ToListAsync();

            tokensInDb.Should().HaveCount(1);
            var stored = tokensInDb.Single();
            stored.TokenHash.Should().Be(AccountService.ComputeTokenHash(response.RefreshToken!));
            stored.TokenHash.Should().NotBe(response.RefreshToken);
            stored.TokenHash.Length.Should().Be(64);
            stored.FamilyId.Length.Should().Be(32);
            stored.IsRevoked.Should().BeFalse();
            stored.ReplacedByTokenHash.Should().BeNull();
        }

        [Fact]
        public async Task RefreshTokenAsync_ValidActiveToken_ShouldRotateTokenWithinSameFamily()
        {
            // Arrange
            const string password = "Password123!";
            var user = await SeedActiveUserAsync(password: password);
            var auth = await _sut.AuthenticateAsync(new AuthenticationRequest
            {
                Email = user.Email!,
                Password = password
            });
            var rt1 = auth.RefreshToken!;
            var rt1Hash = AccountService.ComputeTokenHash(rt1);

            // Act
            var refreshed = await _sut.RefreshTokenAsync(rt1);

            // Assert - Nuevo par de tokens emitido
            refreshed.HasError.Should().BeFalse();
            refreshed.RefreshTokenReuseDetected.Should().BeFalse();
            refreshed.JWToken.Should().NotBeNullOrWhiteSpace();
            refreshed.RefreshToken.Should().NotBeNullOrWhiteSpace();
            refreshed.RefreshToken.Should().NotBe(rt1);
            refreshed.Id.Should().Be(user.Id);
            refreshed.Email.Should().Be(user.Email);

            var rt2 = refreshed.RefreshToken!;
            var rt2Hash = AccountService.ComputeTokenHash(rt2);

            // Assert - Estado en BD: RT1 revocado apuntando a RT2; RT2 activo en la misma FamilyId
            var familyTokens = await _dbContext.Set<RefreshToken>()
                .Where(rt => rt.UserId == user.Id)
                .ToListAsync();

            familyTokens.Should().HaveCount(2);
            var dbRt1 = familyTokens.Single(rt => rt.TokenHash == rt1Hash);
            var dbRt2 = familyTokens.Single(rt => rt.TokenHash == rt2Hash);

            dbRt1.IsRevoked.Should().BeTrue();
            dbRt1.RevokedAt.Should().NotBeNull();
            dbRt1.ReplacedByTokenHash.Should().Be(rt2Hash);

            dbRt2.IsRevoked.Should().BeFalse();
            dbRt2.FamilyId.Should().Be(dbRt1.FamilyId);
            dbRt2.IsActive(DateTime.UtcNow).Should().BeTrue();
        }

        [Fact]
        public async Task RefreshTokenAsync_ReusedRevokedToken_ShouldRevokeEntireFamilyLogWarningWithoutRawTokenAndFlagReuse()
        {
            // Arrange - Autenticar (RT1) y rotar (RT1 -> RT2)
            const string password = "Password123!";
            var user = await SeedActiveUserAsync(password: password);
            var auth = await _sut.AuthenticateAsync(new AuthenticationRequest
            {
                Email = user.Email!,
                Password = password
            });
            var rt1 = auth.RefreshToken!;

            var rotation = await _sut.RefreshTokenAsync(rt1);
            rotation.HasError.Should().BeFalse();
            var rt2 = rotation.RefreshToken!;

            var familyId = (await _dbContext.Set<RefreshToken>()
                .FirstAsync(rt => rt.UserId == user.Id)).FamilyId;

            // Act - Replay attack reutilizando RT1 ya rotado
            var replayResult = await _sut.RefreshTokenAsync(rt1);

            // Assert - Respuesta de error marcada con detección de reutilización
            replayResult.HasError.Should().BeTrue();
            replayResult.RefreshTokenReuseDetected.Should().BeTrue();
            replayResult.JWToken.Should().BeNullOrEmpty();
            replayResult.RefreshToken.Should().BeNullOrEmpty();

            // Assert - Toda la familia (RT1 y RT2) debe quedar revocada en BD
            var tokensInFamily = await _dbContext.Set<RefreshToken>()
                .Where(rt => rt.FamilyId == familyId)
                .ToListAsync();

            tokensInFamily.Should().HaveCount(2);
            tokensInFamily.Should().OnlyContain(rt => rt.IsRevoked);

            // Assert - RT2 ya tampoco puede usarse
            var rt2Attempt = await _sut.RefreshTokenAsync(rt2);
            rt2Attempt.HasError.Should().BeTrue();

            // Assert - Logger registró Warning con FamilyId y UserId, sin exponer tokens crudos
            _logger.Entries.Should().Contain(e =>
                e.Level == LogLevel.Warning &&
                e.Message.Contains(familyId, StringComparison.Ordinal) &&
                e.Message.Contains(user.Id, StringComparison.Ordinal) &&
                !e.Message.Contains(rt1, StringComparison.Ordinal) &&
                !e.Message.Contains(rt2, StringComparison.Ordinal));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task RefreshTokenAsync_EmptyOrNullToken_ShouldReturnError(string? rawToken)
        {
            // Act
            var result = await _sut.RefreshTokenAsync(rawToken!);

            // Assert
            result.HasError.Should().BeTrue();
            result.JWToken.Should().BeNullOrEmpty();
            result.RefreshToken.Should().BeNullOrEmpty();
        }

        [Fact]
        public async Task RefreshTokenAsync_UnknownToken_ShouldReturnError()
        {
            // Act
            var result = await _sut.RefreshTokenAsync("non-existent-opaque-token-12345");

            // Assert
            result.HasError.Should().BeTrue();
            result.RefreshTokenReuseDetected.Should().BeFalse();
        }

        [Fact]
        public async Task RefreshTokenAsync_ExpiredToken_ShouldReturnErrorWithoutIssuingNewToken()
        {
            // Arrange
            var user = await SeedActiveUserAsync();
            const string rawExpired = "expired-raw-token-value";
            var expiredEntity = new RefreshToken
            {
                UserId = user.Id,
                TokenHash = AccountService.ComputeTokenHash(rawExpired),
                FamilyId = Guid.NewGuid().ToString("N"),
                CreatedAt = DateTime.UtcNow.AddDays(-10),
                ExpiresAt = DateTime.UtcNow.AddMinutes(-1)
            };
            await _dbContext.Set<RefreshToken>().AddAsync(expiredEntity);
            await _dbContext.SaveChangesAsync();

            // Act
            var result = await _sut.RefreshTokenAsync(rawExpired);

            // Assert
            result.HasError.Should().BeTrue();
            result.JWToken.Should().BeNullOrEmpty();
            result.RefreshToken.Should().BeNullOrEmpty();
            (await _dbContext.Set<RefreshToken>().CountAsync(rt => rt.UserId == user.Id)).Should().Be(1);
        }

        [Fact]
        public async Task RefreshTokenAsync_InactiveLockedOutUser_ShouldRevokeFamilyAndReturnError()
        {
            // Arrange
            var user = await SeedActiveUserAsync(password: "Password123!");
            var auth = await _sut.AuthenticateAsync(new AuthenticationRequest
            {
                Email = user.Email!,
                Password = "Password123!"
            });
            var rt1 = auth.RefreshToken!;

            // Inactivar usuario después del login
            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddDays(15));

            // Act
            var result = await _sut.RefreshTokenAsync(rt1);

            // Assert
            result.HasError.Should().BeTrue();
            result.JWToken.Should().BeNullOrEmpty();
            var tokens = await _dbContext.Set<RefreshToken>().Where(rt => rt.UserId == user.Id).ToListAsync();
            tokens.Should().OnlyContain(rt => rt.IsRevoked);
        }

        [Fact]
        public async Task RefreshTokenAsync_UnconfirmedOrDeletedUser_ShouldRevokeFamilyAndReturnError()
        {
            // Arrange - Usuario con correo sin confirmar que posee token activo
            var unconfirmedUser = await SeedActiveUserAsync(
                email: "unconfirmed@realestate.test",
                userName: "unconfirmeduser",
                emailConfirmed: false);
            const string rawTokenUnconfirmed = "raw-token-unconfirmed-user";
            var familyUnconfirmed = Guid.NewGuid().ToString("N");
            await _dbContext.Set<RefreshToken>().AddAsync(new RefreshToken
            {
                UserId = unconfirmedUser.Id,
                TokenHash = AccountService.ComputeTokenHash(rawTokenUnconfirmed),
                FamilyId = familyUnconfirmed,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(7)
            });

            // Arrange - Token huérfano cuyo usuario ya no existe
            const string rawTokenMissingUser = "raw-token-missing-user";
            var familyMissing = Guid.NewGuid().ToString("N");
            await _dbContext.Set<RefreshToken>().AddAsync(new RefreshToken
            {
                UserId = "deleted-user-id",
                TokenHash = AccountService.ComputeTokenHash(rawTokenMissingUser),
                FamilyId = familyMissing,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(7)
            });
            await _dbContext.SaveChangesAsync();

            // Act
            var unconfirmedResult = await _sut.RefreshTokenAsync(rawTokenUnconfirmed);
            var missingResult = await _sut.RefreshTokenAsync(rawTokenMissingUser);

            // Assert
            unconfirmedResult.HasError.Should().BeTrue();
            missingResult.HasError.Should().BeTrue();
            (await _dbContext.Set<RefreshToken>().SingleAsync(rt => rt.FamilyId == familyUnconfirmed))
                .IsRevoked.Should().BeTrue();
            (await _dbContext.Set<RefreshToken>().SingleAsync(rt => rt.FamilyId == familyMissing))
                .IsRevoked.Should().BeTrue();
        }

        [Fact]
        public async Task RevokeRefreshTokenAsync_WithValidRawToken_ShouldRevokeFamilyAndReturnTrue()
        {
            // Arrange
            var user = await SeedActiveUserAsync(password: "Password123!");
            var auth = await _sut.AuthenticateAsync(new AuthenticationRequest
            {
                Email = user.Email!,
                Password = "Password123!"
            });
            var rt1 = auth.RefreshToken!;

            // Act - Intento con userId distinto debe fallar sin revocar
            var wrongOwnerRevoke = await _sut.RevokeRefreshTokenAsync(rt1, "another-user-id");
            wrongOwnerRevoke.Should().BeFalse();

            // Act - Revocación legítima
            var revoked = await _sut.RevokeRefreshTokenAsync(rt1, user.Id);

            // Assert
            revoked.Should().BeTrue();
            var stored = await _dbContext.Set<RefreshToken>().SingleAsync(rt => rt.UserId == user.Id);
            stored.IsRevoked.Should().BeTrue();
        }

        [Fact]
        public async Task RevokeRefreshTokenAsync_WithEmptyTokenAndValidUserId_ShouldRevokeAllActiveTokensForUser()
        {
            // Arrange - Dos sesiones (familias distintas) para el mismo usuario
            var user = await SeedActiveUserAsync(password: "Password123!");
            await _sut.AuthenticateAsync(new AuthenticationRequest { Email = user.Email!, Password = "Password123!" });
            await _sut.AuthenticateAsync(new AuthenticationRequest { Email = user.Email!, Password = "Password123!" });

            // Act
            var result = await _sut.RevokeRefreshTokenAsync(string.Empty, user.Id);

            // Assert
            result.Should().BeTrue();
            var tokens = await _dbContext.Set<RefreshToken>().Where(rt => rt.UserId == user.Id).ToListAsync();
            tokens.Should().HaveCount(2);
            tokens.Should().OnlyContain(rt => rt.IsRevoked);
        }

        [Fact]
        public async Task RevokeRefreshTokenAsync_WithEmptyTokenAndEmptyUserId_ShouldReturnFalse()
        {
            // Act
            var result = await _sut.RevokeRefreshTokenAsync(string.Empty, null);

            // Assert
            result.Should().BeFalse();
        }

        public void Dispose()
        {
            _dbContext.Dispose();
        }

        private sealed class InMemoryTestLogger<T> : ILogger<T>
        {
            public List<(LogLevel Level, string Message)> Entries { get; } = new();

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                Entries.Add((logLevel, formatter(state, exception)));
            }
        }
    }
}
