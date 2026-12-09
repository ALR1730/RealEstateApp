using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using RealEstateApp.Core.Application.DTOs.Payment;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.ViewModels.Subscription;
using RealEstateApp.Presentation.WebApi.Controllers.v1;
using Xunit;

namespace RealEstateApp.UnitTests.Controllers
{
    /// <summary>
    /// Pruebas TDD (Fase Red) para el sub-bloque 2.4:
    /// Idempotencia en SubscriptionsController.Upgrade y verificación HMAC + idempotencia en WebhooksController.
    /// </summary>
    public class PaymentsAndWebhooksControllerTests
    {
        private readonly Mock<ISubscriptionService> _subscriptionServiceMock;
        private readonly Mock<IIdempotencyService> _idempotencyServiceMock;
        private readonly Mock<IPaymentService> _paymentServiceMock;
        private readonly Mock<IWebhookSignatureVerifier> _signatureVerifierMock;

        public PaymentsAndWebhooksControllerTests()
        {
            _subscriptionServiceMock = new Mock<ISubscriptionService>();
            _idempotencyServiceMock = new Mock<IIdempotencyService>();
            _paymentServiceMock = new Mock<IPaymentService>();
            _signatureVerifierMock = new Mock<IWebhookSignatureVerifier>();
        }

        // ==================== SubscriptionsController.Upgrade ====================

        [Fact]
        public void SubscriptionsController_ConstantesYAtributos_DebenExponerCabeceraIdempotencyKeyYAuthorizeAgent()
        {
            // Arrange
            SubscriptionsController.IdempotencyHeaderName.Should().Be("Idempotency-Key");

            var upgradeMethod = typeof(SubscriptionsController).GetMethod(nameof(SubscriptionsController.Upgrade));
            upgradeMethod.Should().NotBeNull();

            var httpPost = upgradeMethod!.GetCustomAttribute<HttpPostAttribute>();
            var authorize = upgradeMethod!.GetCustomAttribute<AuthorizeAttribute>();

            // Act - Verificar constructor retrocompatible de un parámetro
            var legacyController = new SubscriptionsController(_subscriptionServiceMock.Object);

            // Assert
            legacyController.Should().NotBeNull();
            httpPost.Should().NotBeNull();
            httpPost!.Template.Should().Be("upgrade");
            authorize.Should().NotBeNull();
            authorize!.Roles.Should().Be("Agent");
        }

        [Fact]
        public async Task Upgrade_DebeRetornar401Unauthorized_CuandoUsuarioNoEstaAutenticado()
        {
            // Arrange
            var controller = CreateSubscriptionsController(userId: null, idempotencyKey: "idem-unauth-1");
            var request = new SubscriptionsController.UpgradeSubscriptionRequest { PlanId = 2 };

            // Act
            var result = await controller.Upgrade(request);

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
            _subscriptionServiceMock.Verify(s => s.SubscribeAgentAsync(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
            _paymentServiceMock.Verify(p => p.ProcessPaymentAsync(It.IsAny<PaymentRequest>()), Times.Never);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("key with spaces")]
        [InlineData("key;drop table")]
        [InlineData("../traversal")]
        [InlineData("<script>alert(1)</script>")]
        public async Task Upgrade_DebeRetornar400BadRequest_CuandoCabeceraIdempotencyKeyFaltaOEsInvalida(string? invalidKey)
        {
            // Arrange
            var controller = CreateSubscriptionsController(userId: "agent-1", idempotencyKey: invalidKey);
            var request = new SubscriptionsController.UpgradeSubscriptionRequest { PlanId = 2 };

            // Act
            var result = await controller.Upgrade(request);

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
            _subscriptionServiceMock.Verify(s => s.SubscribeAgentAsync(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
            _paymentServiceMock.Verify(p => p.ProcessPaymentAsync(It.IsAny<PaymentRequest>()), Times.Never);
        }

        [Fact]
        public async Task Upgrade_DebeRetornar400BadRequest_CuandoCabeceraIdempotencyKeyExcede128Caracteres()
        {
            // Arrange
            var oversizedKey = new string('k', 129);
            var controller = CreateSubscriptionsController(userId: "agent-1", idempotencyKey: oversizedKey);
            var request = new SubscriptionsController.UpgradeSubscriptionRequest { PlanId = 2 };

            // Act
            var result = await controller.Upgrade(request);

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
            _subscriptionServiceMock.Verify(s => s.SubscribeAgentAsync(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public async Task Upgrade_DebeRetornar409Conflict_CuandoClaveIdempotenteSeReutilizaConPayloadDistinto()
        {
            // Arrange
            const string userId = "agent-1";
            const string key = "upgrade-conflict-001";
            var requestHash = new string('a', 64);

            _idempotencyServiceMock
                .Setup(s => s.ComputeRequestHash(It.IsAny<string>()))
                .Returns(requestHash);
            _idempotencyServiceMock
                .Setup(s => s.TryGetAsync(key, userId, It.IsAny<string>(), requestHash))
                .ReturnsAsync(new IdempotencyLookupResult
                {
                    Found = true,
                    HasPayloadConflict = true,
                    StatusCode = StatusCodes.Status200OK,
                    ResponsePayload = "{\"success\":true}"
                });

            var controller = CreateSubscriptionsController(userId: userId, idempotencyKey: key);
            var request = new SubscriptionsController.UpgradeSubscriptionRequest { PlanId = 3 };

            // Act
            var result = await controller.Upgrade(request);

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().Be(StatusCodes.Status409Conflict);
            _paymentServiceMock.Verify(p => p.ProcessPaymentAsync(It.IsAny<PaymentRequest>()), Times.Never);
            _subscriptionServiceMock.Verify(s => s.SubscribeAgentAsync(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
            _idempotencyServiceMock.Verify(
                s => s.SaveAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<TimeSpan?>()),
                Times.Never);
        }

        [Fact]
        public async Task Upgrade_DebeRetornar200CacheadoSinVolverACobrarNiSuscribir_CuandoHayHitValido()
        {
            // Arrange
            const string userId = "agent-1";
            const string key = "upgrade-replay-001";
            var requestHash = new string('b', 64);
            const string cachedResponse = "{\"success\":true,\"message\":\"¡Suscripción actualizada exitosamente!\",\"cached\":true}";

            _idempotencyServiceMock
                .Setup(s => s.ComputeRequestHash(It.IsAny<string>()))
                .Returns(requestHash);
            _idempotencyServiceMock
                .Setup(s => s.TryGetAsync(key, userId, It.IsAny<string>(), requestHash))
                .ReturnsAsync(new IdempotencyLookupResult
                {
                    Found = true,
                    HasPayloadConflict = false,
                    StatusCode = StatusCodes.Status200OK,
                    ResponsePayload = cachedResponse
                });

            var controller = CreateSubscriptionsController(userId: userId, idempotencyKey: key);
            var request = new SubscriptionsController.UpgradeSubscriptionRequest { PlanId = 2, PaymentMethodId = "pm_tok" };

            // Act
            var result = await controller.Upgrade(request);

            // Assert
            var (statusCode, body) = ExtractStatusAndBody(result);
            statusCode.Should().Be(StatusCodes.Status200OK);
            body.Should().Contain("Suscripci");

            _paymentServiceMock.Verify(p => p.ProcessPaymentAsync(It.IsAny<PaymentRequest>()), Times.Never);
            _subscriptionServiceMock.Verify(s => s.SubscribeAgentAsync(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
            _idempotencyServiceMock.Verify(
                s => s.SaveAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<TimeSpan?>()),
                Times.Never);
        }

        [Fact]
        public async Task Upgrade_DebeCobrarSuscribirYGuardarIdempotencia_CuandoPlanEsDePagoYEsCacheMiss()
        {
            // Arrange
            const string userId = "agent-paid-1";
            const string key = "upgrade-paid-001";
            var requestHash = new string('c', 64);
            var plan = new SubscriptionPlanViewModel
            {
                Id = 2,
                Name = "Pro",
                MonthlyPrice = 2500m,
                MaxActiveProperties = 25,
                IsActive = true
            };
            var activeSub = new AgentSubscriptionViewModel
            {
                Id = 10,
                AgentId = userId,
                SubscriptionPlanId = 2,
                PlanName = "Pro",
                MonthlyPrice = 2500m,
                IsActive = true
            };

            _idempotencyServiceMock
                .Setup(s => s.ComputeRequestHash(It.IsAny<string>()))
                .Returns(requestHash);
            _idempotencyServiceMock
                .Setup(s => s.TryGetAsync(key, userId, It.Is<string>(r => !string.IsNullOrWhiteSpace(r)), requestHash))
                .ReturnsAsync(new IdempotencyLookupResult { Found = false });

            _subscriptionServiceMock.Setup(s => s.GetPlanByIdAsync(2)).ReturnsAsync(plan);
            _paymentServiceMock
                .Setup(p => p.ProcessPaymentAsync(It.Is<PaymentRequest>(r =>
                    r.Amount == 2500m &&
                    r.ClienteId == userId)))
                .ReturnsAsync(new PaymentResponse
                {
                    Success = true,
                    HasError = false,
                    TransactionId = "txn_pro_001",
                    Amount = 2500m,
                    ProcessedAt = DateTime.UtcNow
                });
            _subscriptionServiceMock.Setup(s => s.SubscribeAgentAsync(userId, 2)).ReturnsAsync(true);
            _subscriptionServiceMock.Setup(s => s.GetCurrentSubscriptionByAgentIdAsync(userId)).ReturnsAsync(activeSub);

            var controller = CreateSubscriptionsController(userId: userId, idempotencyKey: key);
            var request = new SubscriptionsController.UpgradeSubscriptionRequest { PlanId = 2, PaymentMethodId = "pm_123" };

            // Act
            var result = await controller.Upgrade(request);

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().Be(StatusCodes.Status200OK);

            _paymentServiceMock.Verify(
                p => p.ProcessPaymentAsync(It.Is<PaymentRequest>(r => r.Amount == 2500m && r.ClienteId == userId)),
                Times.Once);
            _subscriptionServiceMock.Verify(s => s.SubscribeAgentAsync(userId, 2), Times.Once);
            _idempotencyServiceMock.Verify(
                s => s.SaveAsync(
                    key,
                    userId,
                    It.Is<string>(r => !string.IsNullOrWhiteSpace(r)),
                    requestHash,
                    StatusCodes.Status200OK,
                    It.Is<string>(payload => !string.IsNullOrWhiteSpace(payload)),
                    It.IsAny<TimeSpan?>()),
                Times.Once);
        }

        [Fact]
        public async Task Upgrade_DebeOmitirCobroEnPaymentService_CuandoPlanEsGratuito()
        {
            // Arrange
            const string userId = "agent-free-1";
            const string key = "upgrade-free-001";
            var requestHash = new string('d', 64);
            var freePlan = new SubscriptionPlanViewModel
            {
                Id = 1,
                Name = "Básico",
                MonthlyPrice = 0m,
                MaxActiveProperties = 3,
                IsActive = true
            };

            _idempotencyServiceMock.Setup(s => s.ComputeRequestHash(It.IsAny<string>())).Returns(requestHash);
            _idempotencyServiceMock
                .Setup(s => s.TryGetAsync(key, userId, It.IsAny<string>(), requestHash))
                .ReturnsAsync(new IdempotencyLookupResult { Found = false });
            _subscriptionServiceMock.Setup(s => s.GetPlanByIdAsync(1)).ReturnsAsync(freePlan);
            _subscriptionServiceMock.Setup(s => s.SubscribeAgentAsync(userId, 1)).ReturnsAsync(true);
            _subscriptionServiceMock
                .Setup(s => s.GetCurrentSubscriptionByAgentIdAsync(userId))
                .ReturnsAsync(new AgentSubscriptionViewModel { Id = 1, AgentId = userId, SubscriptionPlanId = 1, PlanName = "Básico" });

            var controller = CreateSubscriptionsController(userId: userId, idempotencyKey: key);
            var request = new SubscriptionsController.UpgradeSubscriptionRequest { PlanId = 1 };

            // Act
            var result = await controller.Upgrade(request);

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().Be(StatusCodes.Status200OK);
            _paymentServiceMock.Verify(p => p.ProcessPaymentAsync(It.IsAny<PaymentRequest>()), Times.Never);
            _subscriptionServiceMock.Verify(s => s.SubscribeAgentAsync(userId, 1), Times.Once);
            _idempotencyServiceMock.Verify(
                s => s.SaveAsync(key, userId, It.IsAny<string>(), requestHash, StatusCodes.Status200OK, It.IsAny<string>(), It.IsAny<TimeSpan?>()),
                Times.Once);
        }

        [Fact]
        public async Task Upgrade_NoDebeSuscribir_CuandoPaymentServiceFallaEnPlanDePago()
        {
            // Arrange
            const string userId = "agent-fail-1";
            const string key = "upgrade-pay-fail-001";
            var requestHash = new string('e', 64);

            _idempotencyServiceMock.Setup(s => s.ComputeRequestHash(It.IsAny<string>())).Returns(requestHash);
            _idempotencyServiceMock
                .Setup(s => s.TryGetAsync(key, userId, It.IsAny<string>(), requestHash))
                .ReturnsAsync(new IdempotencyLookupResult { Found = false });
            _subscriptionServiceMock.Setup(s => s.GetPlanByIdAsync(2)).ReturnsAsync(new SubscriptionPlanViewModel
            {
                Id = 2,
                Name = "Pro",
                MonthlyPrice = 2500m,
                IsActive = true
            });
            _paymentServiceMock
                .Setup(p => p.ProcessPaymentAsync(It.IsAny<PaymentRequest>()))
                .ReturnsAsync(new PaymentResponse
                {
                    Success = false,
                    HasError = true,
                    Error = "Tarjeta rechazada"
                });

            var controller = CreateSubscriptionsController(userId: userId, idempotencyKey: key);
            var request = new SubscriptionsController.UpgradeSubscriptionRequest { PlanId = 2 };

            // Act
            var result = await controller.Upgrade(request);

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().BeOneOf(StatusCodes.Status400BadRequest, StatusCodes.Status402PaymentRequired);
            _subscriptionServiceMock.Verify(s => s.SubscribeAgentAsync(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
            _idempotencyServiceMock.Verify(
                s => s.SaveAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), StatusCodes.Status200OK, It.IsAny<string>(), It.IsAny<TimeSpan?>()),
                Times.Never);
        }

        [Fact]
        public async Task Upgrade_DebeRetornar400BadRequest_CuandoPlanIdEsInvalido()
        {
            // Arrange
            var controller = CreateSubscriptionsController(userId: "agent-1", idempotencyKey: "upgrade-invalid-plan-1");
            var request = new SubscriptionsController.UpgradeSubscriptionRequest { PlanId = 0 };

            // Act
            var result = await controller.Upgrade(request);

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
            _paymentServiceMock.Verify(p => p.ProcessPaymentAsync(It.IsAny<PaymentRequest>()), Times.Never);
            _subscriptionServiceMock.Verify(s => s.SubscribeAgentAsync(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        // ==================== WebhooksController ====================

        [Fact]
        public void WebhooksController_ConstantesYRutas_DebenExponerCabecerasEsperadasYAllowAnonymous()
        {
            // Arrange
            WebhooksController.IdempotencyHeaderName.Should().Be("Idempotency-Key");
            WebhooksController.StripeSignatureHeaderName.Should().Be("Stripe-Signature");
            WebhooksController.GenericSignatureHeaderName.Should().Be("X-Webhook-Signature");

            var routeAttr = typeof(WebhooksController).GetCustomAttribute<RouteAttribute>();
            var postMethod = FindWebhookPostMethod();
            var httpPostAttr = postMethod.GetCustomAttribute<HttpPostAttribute>();
            var allowAnonymousAttr = postMethod.GetCustomAttribute<AllowAnonymousAttribute>()
                ?? typeof(WebhooksController).GetCustomAttribute<AllowAnonymousAttribute>();

            // Assert
            routeAttr.Should().NotBeNull();
            routeAttr!.Template.Should().Be("api/v1/webhooks");
            httpPostAttr.Should().NotBeNull();
            httpPostAttr!.Template.Should().Be("{provider}");
            allowAnonymousAttr.Should().NotBeNull();
        }

        [Theory]
        [InlineData("paypal")]
        [InlineData("mercadopago")]
        [InlineData("")]
        [InlineData("../stripe")]
        public async Task Webhooks_DebeRetornar400BadRequest_CuandoProveedorNoEsSoportado(string provider)
        {
            // Arrange
            var controller = CreateWebhooksController(
                rawBody: "{\"id\":\"evt_1\"}",
                idempotencyKey: "evt_1");

            // Act
            var result = await InvokeWebhookPostAsync(controller, provider);

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
            _idempotencyServiceMock.Verify(
                s => s.SaveAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<TimeSpan?>()),
                Times.Never);
        }

        [Theory]
        [InlineData("stripe", null)]
        [InlineData("stripe", "t=1700000000,v1=invalid")]
        [InlineData("generic", null)]
        [InlineData("generic", "sha256=invalidsig")]
        public async Task Webhooks_DebeRetornar401Unauthorized_CuandoFirmaEsInvalidaOEstaAusente(
            string provider,
            string? signatureHeader)
        {
            // Arrange
            const string rawBody = "{\"id\":\"evt_unauth_1\",\"type\":\"charge.succeeded\"}";
            _signatureVerifierMock
                .Setup(v => v.VerifySignature(provider, rawBody, signatureHeader, It.IsAny<DateTime?>()))
                .Returns(false);

            var controller = CreateWebhooksController(
                rawBody: rawBody,
                idempotencyKey: "evt_unauth_1",
                stripeSignature: provider == "stripe" ? signatureHeader : null,
                genericSignature: provider == "generic" ? signatureHeader : null);

            // Act
            var result = await InvokeWebhookPostAsync(controller, provider);

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
            _idempotencyServiceMock.Verify(
                s => s.TryGetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
            _idempotencyServiceMock.Verify(
                s => s.SaveAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<TimeSpan?>()),
                Times.Never);
        }

        [Theory]
        [InlineData("Stripe", "t=1796320800,v1=validhex", null)]
        [InlineData("GENERIC", null, "sha256=validhex")]
        public async Task Webhooks_DebeLeerCabeceraDeFirmaSegunProveedorCaseInsensitive(
            string provider,
            string? stripeHeader,
            string? genericHeader)
        {
            // Arrange
            const string rawBody = "{\"id\":\"evt_header_route_1\",\"type\":\"payment_intent.succeeded\"}";
            var expectedHeader = stripeHeader ?? genericHeader;
            var requestHash = new string('f', 64);

            _signatureVerifierMock
                .Setup(v => v.VerifySignature(
                    It.Is<string>(p => string.Equals(p, provider, StringComparison.OrdinalIgnoreCase)),
                    rawBody,
                    expectedHeader,
                    It.IsAny<DateTime?>()))
                .Returns(true);
            _idempotencyServiceMock.Setup(s => s.ComputeRequestHash(rawBody)).Returns(requestHash);
            _idempotencyServiceMock
                .Setup(s => s.TryGetAsync("evt_header_route_1", It.IsAny<string>(), It.IsAny<string>(), requestHash))
                .ReturnsAsync(new IdempotencyLookupResult { Found = false });

            var controller = CreateWebhooksController(
                rawBody: rawBody,
                idempotencyKey: null,
                stripeSignature: stripeHeader,
                genericSignature: genericHeader);

            // Act
            var result = await InvokeWebhookPostAsync(controller, provider);

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().Be(StatusCodes.Status200OK);
            _signatureVerifierMock.Verify(
                v => v.VerifySignature(
                    It.Is<string>(p => string.Equals(p, provider, StringComparison.OrdinalIgnoreCase)),
                    rawBody,
                    expectedHeader,
                    It.IsAny<DateTime?>()),
                Times.Once);
        }

        [Theory]
        [InlineData("{\"type\":\"charge.succeeded\"}", null)]
        [InlineData("not-valid-json", null)]
        [InlineData("{\"id\":\"invalid id with spaces!\"}", null)]
        [InlineData("{\"id\":\"evt_ok\"}", "invalid key with spaces")]
        public async Task Webhooks_DebeRetornar400BadRequest_CuandoNoHayClaveIdempotenteValidaEnCabeceraNiJson(
            string rawBody,
            string? headerKey)
        {
            // Arrange
            const string sig = "t=1796320800,v1=ok";
            _signatureVerifierMock
                .Setup(v => v.VerifySignature("stripe", rawBody, sig, It.IsAny<DateTime?>()))
                .Returns(true);

            var controller = CreateWebhooksController(
                rawBody: rawBody,
                idempotencyKey: headerKey,
                stripeSignature: sig);

            // Act
            var result = await InvokeWebhookPostAsync(controller, "stripe");

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
            _idempotencyServiceMock.Verify(
                s => s.SaveAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<TimeSpan?>()),
                Times.Never);
        }

        [Fact]
        public async Task Webhooks_DebeResolverClaveIdempotenteDesdePropiedadIdDeStripe_CuandoFaltaCabeceraIdempotencyKey()
        {
            // Arrange
            const string rawBody = "{\"id\":\"evt_stripe_998877\",\"type\":\"invoice.paid\"}";
            const string sig = "t=1796320800,v1=valid";
            var requestHash = new string('1', 64);

            _signatureVerifierMock
                .Setup(v => v.VerifySignature("stripe", rawBody, sig, It.IsAny<DateTime?>()))
                .Returns(true);
            _idempotencyServiceMock.Setup(s => s.ComputeRequestHash(rawBody)).Returns(requestHash);
            _idempotencyServiceMock
                .Setup(s => s.TryGetAsync("evt_stripe_998877", It.IsAny<string>(), It.IsAny<string>(), requestHash))
                .ReturnsAsync(new IdempotencyLookupResult { Found = false });

            var controller = CreateWebhooksController(
                rawBody: rawBody,
                idempotencyKey: null,
                stripeSignature: sig);

            // Act
            var result = await InvokeWebhookPostAsync(controller, "stripe");

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().Be(StatusCodes.Status200OK);
            _idempotencyServiceMock.Verify(
                s => s.SaveAsync(
                    "evt_stripe_998877",
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    requestHash,
                    StatusCodes.Status200OK,
                    It.IsAny<string>(),
                    It.IsAny<TimeSpan?>()),
                Times.Once);
        }

        [Fact]
        public async Task Webhooks_DebeRetornar409Conflict_CuandoClaveIdempotenteTieneConflictoDePayload()
        {
            // Arrange
            const string rawBody = "{\"id\":\"evt_conflict_1\",\"amount\":999}";
            const string sig = "sha256=valid";
            var requestHash = new string('2', 64);

            _signatureVerifierMock
                .Setup(v => v.VerifySignature("generic", rawBody, sig, It.IsAny<DateTime?>()))
                .Returns(true);
            _idempotencyServiceMock.Setup(s => s.ComputeRequestHash(rawBody)).Returns(requestHash);
            _idempotencyServiceMock
                .Setup(s => s.TryGetAsync("wh-key-conflict", It.IsAny<string>(), It.IsAny<string>(), requestHash))
                .ReturnsAsync(new IdempotencyLookupResult
                {
                    Found = true,
                    HasPayloadConflict = true,
                    StatusCode = StatusCodes.Status200OK,
                    ResponsePayload = "{\"received\":true}"
                });

            var controller = CreateWebhooksController(
                rawBody: rawBody,
                idempotencyKey: "wh-key-conflict",
                genericSignature: sig);

            // Act
            var result = await InvokeWebhookPostAsync(controller, "generic");

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().Be(StatusCodes.Status409Conflict);
            _idempotencyServiceMock.Verify(
                s => s.SaveAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<TimeSpan?>()),
                Times.Never);
        }

        [Fact]
        public async Task Webhooks_DebeRetornar200CacheadoSinReprocesar_CuandoHayHitIdempotenteValido()
        {
            // Arrange
            const string rawBody = "{\"id\":\"evt_replay_1\",\"type\":\"payment_intent.succeeded\"}";
            const string sig = "t=1796320800,v1=valid";
            const string cachedJson = "{\"received\":true,\"eventId\":\"evt_replay_1\",\"duplicate\":true}";
            var requestHash = new string('3', 64);

            _signatureVerifierMock
                .Setup(v => v.VerifySignature("stripe", rawBody, sig, It.IsAny<DateTime?>()))
                .Returns(true);
            _idempotencyServiceMock.Setup(s => s.ComputeRequestHash(rawBody)).Returns(requestHash);
            _idempotencyServiceMock
                .Setup(s => s.TryGetAsync("evt_replay_1", It.IsAny<string>(), It.IsAny<string>(), requestHash))
                .ReturnsAsync(new IdempotencyLookupResult
                {
                    Found = true,
                    HasPayloadConflict = false,
                    StatusCode = StatusCodes.Status200OK,
                    ResponsePayload = cachedJson
                });

            var controller = CreateWebhooksController(
                rawBody: rawBody,
                idempotencyKey: "evt_replay_1",
                stripeSignature: sig);

            // Act
            var result = await InvokeWebhookPostAsync(controller, "stripe");

            // Assert
            var (statusCode, body) = ExtractStatusAndBody(result);
            statusCode.Should().Be(StatusCodes.Status200OK);
            body.Should().Contain("evt_replay_1");
            _idempotencyServiceMock.Verify(
                s => s.SaveAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<TimeSpan?>()),
                Times.Never);
        }

        [Fact]
        public async Task Webhooks_DebePersistirIdempotenciaYRetornar200Ok_EnCacheMissValidoConCabeceraExplicita()
        {
            // Arrange
            const string rawBody = "{\"event\":\"generic.paid\",\"orderId\":55}";
            const string sig = "sha256=valid";
            const string key = "generic-idem-55";
            var requestHash = new string('4', 64);

            _signatureVerifierMock
                .Setup(v => v.VerifySignature("generic", rawBody, sig, It.IsAny<DateTime?>()))
                .Returns(true);
            _idempotencyServiceMock.Setup(s => s.ComputeRequestHash(rawBody)).Returns(requestHash);
            _idempotencyServiceMock
                .Setup(s => s.TryGetAsync(key, It.IsAny<string>(), It.IsAny<string>(), requestHash))
                .ReturnsAsync(new IdempotencyLookupResult { Found = false });

            var controller = CreateWebhooksController(
                rawBody: rawBody,
                idempotencyKey: key,
                genericSignature: sig);

            // Act
            var result = await InvokeWebhookPostAsync(controller, "generic");

            // Assert
            var status = result.Should().BeAssignableTo<IStatusCodeActionResult>().Subject;
            status.StatusCode.Should().Be(StatusCodes.Status200OK);
            _idempotencyServiceMock.Verify(
                s => s.SaveAsync(
                    key,
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    requestHash,
                    StatusCodes.Status200OK,
                    It.IsAny<string>(),
                    It.IsAny<TimeSpan?>()),
                Times.Once);
        }

        // ==================== Helpers ====================

        private SubscriptionsController CreateSubscriptionsController(string? userId, string? idempotencyKey)
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Path = "/api/v1/subscriptions/upgrade";
            httpContext.Request.Method = HttpMethods.Post;

            if (!string.IsNullOrEmpty(userId))
            {
                var identity = new ClaimsIdentity(
                    new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, userId),
                        new Claim(ClaimTypes.Role, "Agent")
                    },
                    "TestAuth");
                httpContext.User = new ClaimsPrincipal(identity);
            }

            if (idempotencyKey is not null)
            {
                httpContext.Request.Headers[SubscriptionsController.IdempotencyHeaderName] = idempotencyKey;
            }

            return new SubscriptionsController(
                _subscriptionServiceMock.Object,
                _idempotencyServiceMock.Object,
                _paymentServiceMock.Object)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = httpContext
                }
            };
        }

        private WebhooksController CreateWebhooksController(
            string rawBody,
            string? idempotencyKey = null,
            string? stripeSignature = null,
            string? genericSignature = null)
        {
            var httpContext = new DefaultHttpContext();
            httpContext.Request.Method = HttpMethods.Post;
            httpContext.Request.ContentType = "application/json";
            httpContext.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(rawBody));

            if (idempotencyKey is not null)
            {
                httpContext.Request.Headers[WebhooksController.IdempotencyHeaderName] = idempotencyKey;
            }

            if (stripeSignature is not null)
            {
                httpContext.Request.Headers[WebhooksController.StripeSignatureHeaderName] = stripeSignature;
            }

            if (genericSignature is not null)
            {
                httpContext.Request.Headers[WebhooksController.GenericSignatureHeaderName] = genericSignature;
            }

            var controller = InstantiateWebhooksController();
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };
            return controller;
        }

        private WebhooksController InstantiateWebhooksController()
        {
            var constructors = typeof(WebhooksController)
                .GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .OrderByDescending(c => c.GetParameters().Length);

            foreach (var ctor in constructors)
            {
                var parameters = ctor.GetParameters();
                var args = new object?[parameters.Length];
                var supported = true;

                for (var i = 0; i < parameters.Length; i++)
                {
                    var pType = parameters[i].ParameterType;
                    if (pType == typeof(IWebhookSignatureVerifier))
                    {
                        args[i] = _signatureVerifierMock.Object;
                    }
                    else if (pType == typeof(IIdempotencyService))
                    {
                        args[i] = _idempotencyServiceMock.Object;
                    }
                    else if (pType == typeof(ILogger<WebhooksController>))
                    {
                        args[i] = new Mock<ILogger<WebhooksController>>().Object;
                    }
                    else if (pType == typeof(IConfiguration))
                    {
                        args[i] = new ConfigurationBuilder().Build();
                    }
                    else if (parameters[i].HasDefaultValue)
                    {
                        args[i] = parameters[i].DefaultValue;
                    }
                    else
                    {
                        supported = false;
                        break;
                    }
                }

                if (supported)
                {
                    return (WebhooksController)ctor.Invoke(args);
                }
            }

            throw new InvalidOperationException("No se encontró un constructor compatible en WebhooksController.");
        }

        private static MethodInfo FindWebhookPostMethod()
        {
            var method = typeof(WebhooksController)
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m =>
                    m.GetCustomAttribute<HttpPostAttribute>()?.Template == "{provider}");

            method.Should().NotBeNull("WebhooksController debe exponer un método con [HttpPost(\"{provider}\")]");
            return method!;
        }

        private static async Task<IActionResult> InvokeWebhookPostAsync(WebhooksController controller, string provider)
        {
            var method = FindWebhookPostMethod();
            var parameters = method.GetParameters();
            var args = new object?[parameters.Length];

            for (var i = 0; i < parameters.Length; i++)
            {
                var pType = parameters[i].ParameterType;
                if (pType == typeof(string))
                {
                    args[i] = provider;
                }
                else if (pType == typeof(CancellationToken))
                {
                    args[i] = CancellationToken.None;
                }
                else if (parameters[i].HasDefaultValue)
                {
                    args[i] = parameters[i].DefaultValue;
                }
                else
                {
                    throw new InvalidOperationException($"Parámetro no soportado en acción webhook: {pType.Name}");
                }
            }

            var invocation = method.Invoke(controller, args);
            if (invocation is Task<IActionResult> taskResult)
            {
                return await taskResult;
            }

            if (invocation is IActionResult syncResult)
            {
                return syncResult;
            }

            throw new InvalidOperationException("La acción webhook debe retornar IActionResult o Task<IActionResult>.");
        }

        private static (int? StatusCode, string Body) ExtractStatusAndBody(IActionResult result)
        {
            if (result is ContentResult contentResult)
            {
                return (contentResult.StatusCode, contentResult.Content ?? string.Empty);
            }

            if (result is ObjectResult objectResult)
            {
                var body = objectResult.Value is string s
                    ? s
                    : JsonSerializer.Serialize(objectResult.Value);
                return (objectResult.StatusCode, body);
            }

            if (result is IStatusCodeActionResult statusCodeResult)
            {
                return (statusCodeResult.StatusCode, string.Empty);
            }

            return (null, string.Empty);
        }
    }
}
