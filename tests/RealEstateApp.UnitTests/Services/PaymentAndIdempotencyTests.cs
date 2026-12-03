using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RealEstateApp.Core.Application.DTOs.Payment;
using RealEstateApp.Core.Application.Settings;
using RealEstateApp.Core.Domain.Entities;
using RealEstateApp.Infrastructure.Persistence.Contexts;
using RealEstateApp.Infrastructure.Persistence.Services;
using RealEstateApp.Infrastructure.Shared.Services;
using Xunit;

namespace RealEstateApp.UnitTests.Services
{
    /// <summary>
    /// Pruebas TDD (Fase Red) para el sub-bloque 2.4:
    /// IdempotencyRecord, IdempotencyService (InMemory real), WebhookSignatureVerifier (HMAC-SHA256)
    /// y guardia de producción en PaymentService.
    /// </summary>
    public class PaymentAndIdempotencyTests : IDisposable
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IdempotencyService _idempotencyService;

        public PaymentAndIdempotencyTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _dbContext = new ApplicationDbContext(options);
            _idempotencyService = new IdempotencyService(_dbContext);
        }

        public void Dispose()
        {
            _dbContext.Dispose();
        }

        // ==================== Contratos de Dominio, Settings y DTOs ====================

        [Fact]
        public void IdempotencyRecord_IsExpired_DebeRespetarLimiteExactoDeExpiracion()
        {
            // Arrange
            var expiresAt = new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Utc);
            var record = new IdempotencyRecord
            {
                Key = "idem-001",
                UserId = "agent-1",
                Route = "/api/v1/subscriptions/upgrade",
                RequestHash = new string('a', 64),
                StatusCode = 200,
                ResponsePayload = "{\"success\":true}",
                CreatedAt = expiresAt.AddHours(-24),
                ExpiresAt = expiresAt
            };

            // Act & Assert
            record.IsExpired(expiresAt.AddSeconds(-1)).Should().BeFalse();
            record.IsExpired(expiresAt).Should().BeTrue();
            record.IsExpired(expiresAt.AddSeconds(1)).Should().BeTrue();
        }

        [Fact]
        public void PaymentSettings_ValoresPorDefecto_DebenCumplirLineaBaseDeSeguridad()
        {
            // Arrange & Act
            var settings = new PaymentSettings();

            // Assert
            settings.Provider.Should().Be("Simulator");
            settings.StripeSecretKey.Should().BeEmpty();
            settings.StripeWebhookSecret.Should().BeEmpty();
            settings.GenericWebhookSecret.Should().BeEmpty();
            settings.AllowDemoModeInProduction.Should().BeFalse();
            settings.WebhookToleranceSeconds.Should().Be(300);
        }

        [Fact]
        public void PaymentRequest_IdempotencyKey_DebeSerOpcionalYAsignable()
        {
            // Arrange & Act
            var request = new PaymentRequest
            {
                Amount = 2500m,
                Currency = "DOP",
                Description = "Plan Pro",
                ClienteId = "agent-1",
                PropertyId = 10
            };

            // Assert
            request.IdempotencyKey.Should().BeNull();

            // Act
            request.IdempotencyKey = "upgrade-agent1-plan2-001";

            // Assert
            request.IdempotencyKey.Should().Be("upgrade-agent1-plan2-001");
        }

        // ==================== IdempotencyService (Anti-Mockitis InMemory) ====================

        [Fact]
        public void ComputeRequestHash_DebeRetornarSha256HexMinusculaDe64Caracteres_ParaCualquierPayload()
        {
            // Arrange
            const string payloadA = "{\"planId\":2,\"paymentMethodId\":\"pm_123\"}";
            const string payloadB = "{\"planId\":3,\"paymentMethodId\":\"pm_123\"}";

            // Act
            var hashA1 = _idempotencyService.ComputeRequestHash(payloadA);
            var hashA2 = _idempotencyService.ComputeRequestHash(payloadA);
            var hashB = _idempotencyService.ComputeRequestHash(payloadB);
            var hashEmpty = _idempotencyService.ComputeRequestHash(string.Empty);

            // Assert
            hashA1.Should().HaveLength(64);
            Regex.IsMatch(hashA1, "^[0-9a-f]{64}$").Should().BeTrue();
            hashA1.Should().Be(hashA2);
            hashA1.Should().NotBe(hashB);
            hashEmpty.Should().Be("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855");
        }

        [Fact]
        public async Task SaveAsync_DebePersistirRegistroConTtlPorDefectoDe24Horas_EnBaseDeDatos()
        {
            // Arrange
            const string key = "sub-upgrade-001";
            const string userId = "agent-100";
            const string route = "/api/v1/subscriptions/upgrade";
            var requestHash = _idempotencyService.ComputeRequestHash("{\"planId\":2}");
            const string responsePayload = "{\"success\":true,\"planId\":2}";
            var beforeSave = DateTime.UtcNow;

            // Act
            await _idempotencyService.SaveAsync(key, userId, route, requestHash, 200, responsePayload);
            var afterSave = DateTime.UtcNow;

            // Assert
            var persisted = await _dbContext.Set<IdempotencyRecord>()
                .SingleOrDefaultAsync(r => r.Key == key && r.UserId == userId && r.Route == route);

            persisted.Should().NotBeNull();
            persisted!.RequestHash.Should().Be(requestHash);
            persisted.StatusCode.Should().Be(200);
            persisted.ResponsePayload.Should().Be(responsePayload);
            persisted.ExpiresAt.Should().BeOnOrAfter(beforeSave.AddHours(24).AddSeconds(-2));
            persisted.ExpiresAt.Should().BeOnOrBefore(afterSave.AddHours(24).AddSeconds(2));
        }

        [Fact]
        public async Task SaveAsync_DebeAplicarTtlPersonalizado_CuandoSeEspecifica()
        {
            // Arrange
            var ttl = TimeSpan.FromMinutes(15);
            var beforeSave = DateTime.UtcNow;

            // Act
            await _idempotencyService.SaveAsync(
                "custom-ttl-key",
                "agent-200",
                "/api/v1/subscriptions/upgrade",
                new string('c', 64),
                201,
                "{\"created\":true}",
                ttl);

            // Assert
            var persisted = await _dbContext.Set<IdempotencyRecord>()
                .SingleAsync(r => r.Key == "custom-ttl-key");
            var delta = persisted.ExpiresAt - beforeSave;
            delta.Should().BeCloseTo(ttl, TimeSpan.FromSeconds(5));
        }

        [Fact]
        public async Task TryGetAsync_DebeRetornarHitConPayloadCacheado_CuandoExisteVigenteYHashCoincide()
        {
            // Arrange
            const string key = "idem-hit-1";
            const string userId = "agent-1";
            const string route = "/api/v1/subscriptions/upgrade";
            var hash = _idempotencyService.ComputeRequestHash("{\"planId\":3}");
            const string cachedJson = "{\"success\":true,\"subscription\":{\"id\":77}}";

            await _idempotencyService.SaveAsync(key, userId, route, hash, 200, cachedJson);

            // Act
            var lookup = await _idempotencyService.TryGetAsync(key, userId, route, hash);

            // Assert
            lookup.Found.Should().BeTrue();
            lookup.HasPayloadConflict.Should().BeFalse();
            lookup.StatusCode.Should().Be(200);
            lookup.ResponsePayload.Should().Be(cachedJson);
        }

        [Fact]
        public async Task TryGetAsync_DebeRetornarConflictoDePayload_CuandoMismaClaveTieneHashDistinto()
        {
            // Arrange
            const string key = "idem-conflict-1";
            const string userId = "agent-1";
            const string route = "/api/v1/subscriptions/upgrade";
            var originalHash = _idempotencyService.ComputeRequestHash("{\"planId\":2}");
            var differentHash = _idempotencyService.ComputeRequestHash("{\"planId\":99}");

            await _idempotencyService.SaveAsync(key, userId, route, originalHash, 200, "{\"success\":true}");

            // Act
            var lookup = await _idempotencyService.TryGetAsync(key, userId, route, differentHash);

            // Assert
            lookup.Found.Should().BeTrue();
            lookup.HasPayloadConflict.Should().BeTrue();
        }

        [Fact]
        public async Task TryGetAsync_DebeRetornarNoEncontrado_CuandoRegistroEstaExpirado()
        {
            // Arrange
            const string key = "idem-expired-1";
            const string userId = "agent-1";
            const string route = "/api/v1/subscriptions/upgrade";
            var hash = new string('d', 64);

            _dbContext.Set<IdempotencyRecord>().Add(new IdempotencyRecord
            {
                Key = key,
                UserId = userId,
                Route = route,
                RequestHash = hash,
                StatusCode = 200,
                ResponsePayload = "{\"stale\":true}",
                CreatedAt = DateTime.UtcNow.AddHours(-25),
                ExpiresAt = DateTime.UtcNow.AddSeconds(-1)
            });
            await _dbContext.SaveChangesAsync();

            // Act
            var lookup = await _idempotencyService.TryGetAsync(key, userId, route, hash);

            // Assert
            lookup.Found.Should().BeFalse();
            lookup.HasPayloadConflict.Should().BeFalse();
        }

        [Fact]
        public async Task TryGetAsync_DebeAislarRegistrosPorUsuarioYRuta_CuandoSeReutilizaLaMismaClave()
        {
            // Arrange
            const string sharedKey = "shared-key-001";
            const string routeUpgrade = "/api/v1/subscriptions/upgrade";
            const string routeWebhook = "/api/v1/webhooks/stripe";
            var hash = new string('e', 64);

            await _idempotencyService.SaveAsync(sharedKey, "agent-A", routeUpgrade, hash, 200, "{\"ok\":1}");

            // Act
            var otherUserLookup = await _idempotencyService.TryGetAsync(sharedKey, "agent-B", routeUpgrade, hash);
            var otherRouteLookup = await _idempotencyService.TryGetAsync(sharedKey, "agent-A", routeWebhook, hash);

            // Assert
            otherUserLookup.Found.Should().BeFalse();
            otherRouteLookup.Found.Should().BeFalse();
        }

        // ==================== WebhookSignatureVerifier ====================

        [Theory]
        [InlineData("stripe")]
        [InlineData("Stripe")]
        [InlineData("STRIPE")]
        public void VerifySignature_Stripe_DebeRetornarTrue_CuandoFirmaYTimestampSonValidos(string provider)
        {
            // Arrange
            const string secret = "whsec_test_stripe_secret_123456";
            const string rawPayload = "{\"id\":\"evt_123\",\"type\":\"invoice.payment_succeeded\"}";
            var utcNow = new DateTime(2026, 12, 3, 18, 0, 0, DateTimeKind.Utc);
            var timestamp = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
            var signature = ComputeStripeSignatureHeader(secret, timestamp, rawPayload);

            var config = BuildConfig(new Dictionary<string, string?>
            {
                ["Payments:StripeWebhookSecret"] = secret
            });
            var verifier = new WebhookSignatureVerifier(config);

            // Act
            var isValid = verifier.VerifySignature(provider, rawPayload, signature, utcNow);

            // Assert
            isValid.Should().BeTrue();
        }

        [Fact]
        public void VerifySignature_Stripe_DebeUsarVariableDeEntornoComoFallback_CuandoFaltaEnSeccionPayments()
        {
            // Arrange
            const string secret = "whsec_env_fallback_987654";
            const string rawPayload = "{\"id\":\"evt_env_1\"}";
            var utcNow = new DateTime(2026, 12, 3, 18, 0, 0, DateTimeKind.Utc);
            var timestamp = new DateTimeOffset(utcNow.AddSeconds(-60)).ToUnixTimeSeconds();
            var signature = ComputeStripeSignatureHeader(secret, timestamp, rawPayload);

            var config = BuildConfig(new Dictionary<string, string?>
            {
                ["STRIPE_WEBHOOK_SECRET"] = secret
            });
            var verifier = new WebhookSignatureVerifier(config);

            // Act
            var isValid = verifier.VerifySignature("stripe", rawPayload, signature, utcNow);

            // Assert
            isValid.Should().BeTrue();
        }

        [Theory]
        [InlineData(-301, null)]
        [InlineData(301, null)]
        [InlineData(-61, "60")]
        public void VerifySignature_Stripe_DebeRetornarFalse_CuandoTimestampExcedeVentanaDeTolerancia(
            int offsetSeconds,
            string? customToleranceSeconds)
        {
            // Arrange
            const string secret = "whsec_tolerance_secret";
            const string rawPayload = "{\"id\":\"evt_expired\"}";
            var utcNow = new DateTime(2026, 12, 3, 18, 0, 0, DateTimeKind.Utc);
            var timestamp = new DateTimeOffset(utcNow.AddSeconds(offsetSeconds)).ToUnixTimeSeconds();
            var signature = ComputeStripeSignatureHeader(secret, timestamp, rawPayload);

            var settings = new Dictionary<string, string?>
            {
                ["Payments:StripeWebhookSecret"] = secret
            };
            if (customToleranceSeconds is not null)
            {
                settings["Payments:WebhookToleranceSeconds"] = customToleranceSeconds;
            }

            var verifier = new WebhookSignatureVerifier(BuildConfig(settings));

            // Act
            var isValid = verifier.VerifySignature("stripe", rawPayload, signature, utcNow);

            // Assert
            isValid.Should().BeFalse();
        }

        [Fact]
        public void VerifySignature_Stripe_DebeRetornarFalse_CuandoPayloadFueAlteradoOFirmaEsIncorrecta()
        {
            // Arrange
            const string secret = "whsec_integrity_secret";
            const string originalPayload = "{\"id\":\"evt_1\",\"amount\":1000}";
            const string tamperedPayload = "{\"id\":\"evt_1\",\"amount\":999999}";
            var utcNow = new DateTime(2026, 12, 3, 18, 0, 0, DateTimeKind.Utc);
            var timestamp = new DateTimeOffset(utcNow).ToUnixTimeSeconds();
            var validHeader = ComputeStripeSignatureHeader(secret, timestamp, originalPayload);
            var forgedHeader = ComputeStripeSignatureHeader("wrong_secret", timestamp, originalPayload);

            var verifier = new WebhookSignatureVerifier(BuildConfig(new Dictionary<string, string?>
            {
                ["Payments:StripeWebhookSecret"] = secret
            }));

            // Act
            var tamperedResult = verifier.VerifySignature("stripe", tamperedPayload, validHeader, utcNow);
            var forgedResult = verifier.VerifySignature("stripe", originalPayload, forgedHeader, utcNow);

            // Assert
            tamperedResult.Should().BeFalse();
            forgedResult.Should().BeFalse();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("malformed-header")]
        [InlineData("t=not-a-unix-timestamp,v1=abcdef")]
        [InlineData("t=1796320800")]
        [InlineData("v1=0123456789abcdef")]
        public void VerifySignature_Stripe_DebeRetornarFalse_CuandoCabeceraEsNulaOMalformada(string? malformedHeader)
        {
            // Arrange
            var utcNow = new DateTime(2026, 12, 3, 18, 0, 0, DateTimeKind.Utc);
            var verifier = new WebhookSignatureVerifier(BuildConfig(new Dictionary<string, string?>
            {
                ["Payments:StripeWebhookSecret"] = "whsec_123"
            }));

            // Act
            var isValid = verifier.VerifySignature("stripe", "{\"id\":\"evt_1\"}", malformedHeader, utcNow);

            // Assert
            isValid.Should().BeFalse();
        }

        [Theory]
        [InlineData("generic", true, false)]
        [InlineData("GENERIC", false, false)]
        [InlineData("Generic", true, true)]
        public void VerifySignature_Generic_DebeRetornarTrue_ConCabeceraPrefijadaOHexPuro(
            string provider,
            bool useSha256Prefix,
            bool useEnvFallback)
        {
            // Arrange
            const string secret = "generic_hmac_secret_xyz";
            const string rawPayload = "{\"event\":\"payment.confirmed\",\"reference\":\"ref-42\"}";
            var hex = ComputeHmacSha256Hex(secret, rawPayload);
            var header = useSha256Prefix ? $"sha256={hex}" : hex;

            var settings = new Dictionary<string, string?>
            {
                [useEnvFallback ? "WEBHOOK_SECRET" : "Payments:GenericWebhookSecret"] = secret
            };
            var verifier = new WebhookSignatureVerifier(BuildConfig(settings));

            // Act
            var isValid = verifier.VerifySignature(provider, rawPayload, header);

            // Assert
            isValid.Should().BeTrue();
        }

        [Fact]
        public void VerifySignature_Generic_DebeRetornarFalse_CuandoFirmaEsInvalidaOPayloadModificado()
        {
            // Arrange
            const string secret = "generic_hmac_secret_xyz";
            const string rawPayload = "{\"event\":\"payment.confirmed\",\"amount\":500}";
            var validHeader = $"sha256={ComputeHmacSha256Hex(secret, rawPayload)}";

            var verifier = new WebhookSignatureVerifier(BuildConfig(new Dictionary<string, string?>
            {
                ["Payments:GenericWebhookSecret"] = secret
            }));

            // Act
            var tampered = verifier.VerifySignature("generic", "{\"event\":\"payment.confirmed\",\"amount\":1}", validHeader);
            var wrongHex = verifier.VerifySignature("generic", rawPayload, "sha256=" + new string('0', 64));
            var emptyHeader = verifier.VerifySignature("generic", rawPayload, null);

            // Assert
            tampered.Should().BeFalse();
            wrongHex.Should().BeFalse();
            emptyHeader.Should().BeFalse();
        }

        [Theory]
        [InlineData("paypal")]
        [InlineData("")]
        [InlineData("../stripe")]
        [InlineData("stripe")]
        [InlineData("generic")]
        public void VerifySignature_DebeRetornarFalse_CuandoProveedorNoEsSoportadoOFaltaSecreto(string provider)
        {
            // Arrange - configuración vacía sin secretos
            var verifier = new WebhookSignatureVerifier(BuildConfig(new Dictionary<string, string?>()));

            // Act
            var isValid = verifier.VerifySignature(provider, "{\"id\":\"evt_1\"}", "t=1796320800,v1=abc");

            // Assert
            isValid.Should().BeFalse();
        }

        // ==================== PaymentService (Guardia de Producción) ====================

        [Theory]
        [InlineData(null)]
        [InlineData("Development")]
        [InlineData("Testing")]
        public async Task PaymentService_EnEntornosNoProductivosORetrocompatible_DebeProcesarPagoYReembolsoSimulados(
            string? environment)
        {
            // Arrange
            PaymentService sut;
            if (environment is null)
            {
                sut = new PaymentService();
            }
            else
            {
                var config = BuildConfig(new Dictionary<string, string?>
                {
                    ["ASPNETCORE_ENVIRONMENT"] = environment
                });
                sut = new PaymentService(new InMemoryTestLogger<PaymentService>(), config);
            }

            var request = new PaymentRequest
            {
                Amount = 1999.00m,
                Currency = "DOP",
                Description = "Suscripción Plan Pro",
                ClienteId = "agent-1",
                PropertyId = 1,
                IdempotencyKey = "idem-dev-001"
            };

            // Act
            var paymentResult = await sut.ProcessPaymentAsync(request);
            var refundResult = await sut.RefundPaymentAsync(paymentResult.TransactionId);

            // Assert
            paymentResult.Success.Should().BeTrue();
            paymentResult.HasError.Should().BeFalse();
            paymentResult.TransactionId.Should().NotBeNullOrWhiteSpace();
            paymentResult.Amount.Should().Be(1999.00m);

            refundResult.Success.Should().BeTrue();
            refundResult.HasError.Should().BeFalse();
        }

        [Theory]
        [InlineData("Production", null)]
        [InlineData("Production", "false")]
        [InlineData("Staging", "false")]
        public async Task PaymentService_EnProduccionOStagingSinStripeKeyYDemoDeshabilitado_DebeLanzarInvalidOperationException(
            string environment,
            string? allowDemoValue)
        {
            // Arrange
            var settings = new Dictionary<string, string?>
            {
                ["ASPNETCORE_ENVIRONMENT"] = environment
            };
            if (allowDemoValue is not null)
            {
                settings["Payments:AllowDemoModeInProduction"] = allowDemoValue;
            }

            var config = BuildConfig(settings);
            var logger = new InMemoryTestLogger<PaymentService>();
            var request = new PaymentRequest
            {
                Amount = 1500m,
                Currency = "DOP",
                Description = "Upgrade Plan",
                ClienteId = "agent-prod",
                PropertyId = 1
            };

            // Act
            Func<Task> actPayment = async () =>
            {
                var sut = new PaymentService(logger, config);
                await sut.ProcessPaymentAsync(request);
            };
            Func<Task> actRefund = async () =>
            {
                var sut = new PaymentService(logger, config);
                await sut.RefundPaymentAsync("txn_prod_123");
            };

            // Assert
            await actPayment.Should().ThrowAsync<InvalidOperationException>();
            await actRefund.Should().ThrowAsync<InvalidOperationException>();
        }

        [Fact]
        public async Task PaymentService_EnProduccionConAllowDemoModeHabilitado_DebeProcesarEnModoDemoYRegistrarWarning()
        {
            // Arrange
            var config = BuildConfig(new Dictionary<string, string?>
            {
                ["ASPNETCORE_ENVIRONMENT"] = "Production",
                ["Payments:AllowDemoModeInProduction"] = "true"
            });
            var logger = new InMemoryTestLogger<PaymentService>();
            var sut = new PaymentService(logger, config);

            var request = new PaymentRequest
            {
                Amount = 3500m,
                Currency = "DOP",
                Description = "Upgrade Demo en Prod",
                ClienteId = "agent-demo",
                PropertyId = 5,
                IdempotencyKey = "idem-demo-prod-1"
            };

            // Act
            var result = await sut.ProcessPaymentAsync(request);

            // Assert
            result.Success.Should().BeTrue();
            result.HasError.Should().BeFalse();
            result.TransactionId.Should().NotBeNullOrWhiteSpace();
            logger.Entries.Should().Contain(e => e.Level == LogLevel.Warning);
        }

        // ==================== Helpers ====================

        private static IConfiguration BuildConfig(IDictionary<string, string?> values)
        {
            return new ConfigurationBuilder()
                .AddInMemoryCollection(values)
                .Build();
        }

        private static string ComputeStripeSignatureHeader(string secret, long unixTimestamp, string rawPayload)
        {
            var signedPayload = $"{unixTimestamp}.{rawPayload}";
            var hex = ComputeHmacSha256Hex(secret, signedPayload);
            return $"t={unixTimestamp},v1={hex}";
        }

        private static string ComputeHmacSha256Hex(string secret, string payload)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var bytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            return Convert.ToHexString(bytes).ToLowerInvariant();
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
