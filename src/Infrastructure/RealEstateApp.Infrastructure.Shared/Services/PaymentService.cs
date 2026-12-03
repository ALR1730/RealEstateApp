using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RealEstateApp.Core.Application.DTOs.Payment;
using RealEstateApp.Core.Application.Interfaces.Services;

namespace RealEstateApp.Infrastructure.Shared.Services
{
    /// <summary>
    /// Servicio de pasarela de pagos con soporte Stripe en producción y simulador controlado para desarrollo/demo.
    /// En entornos no-Development/non-Testing bloquea pagos simulados salvo AllowDemoModeInProduction = true explícito.
    /// </summary>
    public class PaymentService : IPaymentService
    {
        private const string StripePaymentIntentsEndpoint = "https://api.stripe.com/v1/payment_intents";
        private const string StripeRefundsEndpoint = "https://api.stripe.com/v1/refunds";

        private readonly ILogger<PaymentService> _logger;
        private readonly IConfiguration? _configuration;
        private readonly IHttpClientFactory? _httpClientFactory;

        public PaymentService(
            ILogger<PaymentService>? logger = null,
            IConfiguration? configuration = null,
            IHttpClientFactory? httpClientFactory = null)
        {
            _logger = logger ?? NullLogger<PaymentService>.Instance;
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
        }

        public async Task<PaymentResponse> ProcessPaymentAsync(PaymentRequest request)
        {
            var stripeSecretKey = ResolveStripeSecretKey();
            if (!IsNonProductionEnvironment())
            {
                if (!string.IsNullOrWhiteSpace(stripeSecretKey))
                {
                    return await ProcessStripePaymentAsync(request, stripeSecretKey);
                }

                if (!IsDemoModeAllowedInProduction())
                {
                    throw new InvalidOperationException(
                        "Pasarela de pagos no configurada para entorno de producción. Configure 'Payments:StripeSecretKey' / 'STRIPE_SECRET_KEY' o habilite explícitamente 'Payments:AllowDemoModeInProduction=true'.");
                }

                _logger.LogWarning(
                    "Modo demo de pagos activo explícitamente en producción para ClientId: {ClientId}, PropertyId: {PropertyId}.",
                    request.ClienteId,
                    request.PropertyId);
            }

            var response = new PaymentResponse
            {
                Success = true,
                TransactionId = $"TXN-{Guid.NewGuid():N}".ToUpper()[..20],
                Message = $"Pago de separación procesado exitosamente por {request.Amount:C} {request.Currency}",
                ProcessedAt = DateTime.UtcNow,
                Amount = request.Amount,
                HasError = false
            };

            _logger.LogInformation(
                "Pago simulado procesado. TransactionId: {TransactionId}, Amount: {Amount}, Currency: {Currency}, ClientId: {ClientId}, PropertyId: {PropertyId}",
                response.TransactionId,
                request.Amount,
                request.Currency,
                request.ClienteId,
                request.PropertyId);

            return response;
        }

        public async Task<PaymentResponse> RefundPaymentAsync(string transactionId)
        {
            var stripeSecretKey = ResolveStripeSecretKey();
            if (!IsNonProductionEnvironment())
            {
                if (!string.IsNullOrWhiteSpace(stripeSecretKey))
                {
                    return await ProcessStripeRefundAsync(transactionId, stripeSecretKey);
                }

                if (!IsDemoModeAllowedInProduction())
                {
                    throw new InvalidOperationException(
                        "Pasarela de pagos no configurada para reembolsos en entorno de producción. Configure 'Payments:StripeSecretKey' / 'STRIPE_SECRET_KEY' o habilite explícitamente 'Payments:AllowDemoModeInProduction=true'.");
                }

                _logger.LogWarning(
                    "Reembolso ejecutado en modo demo explícito en producción para TransactionId: {TransactionId}.",
                    transactionId);
            }

            var response = new PaymentResponse
            {
                Success = true,
                TransactionId = transactionId,
                Message = $"Reembolso procesado exitosamente para la transacción {transactionId}",
                ProcessedAt = DateTime.UtcNow,
                HasError = false
            };

            _logger.LogInformation(
                "Reembolso simulado procesado. TransactionId: {TransactionId}",
                transactionId);

            return response;
        }

        private async Task<PaymentResponse> ProcessStripePaymentAsync(PaymentRequest request, string stripeSecretKey)
        {
            var amountMinorUnits = Math.Max(1L, (long)Math.Round(request.Amount * 100m, MidpointRounding.AwayFromZero));
            var formFields = new Dictionary<string, string>
            {
                ["amount"] = amountMinorUnits.ToString(CultureInfo.InvariantCulture),
                ["currency"] = (string.IsNullOrWhiteSpace(request.Currency) ? "dop" : request.Currency).Trim().ToLowerInvariant(),
                ["description"] = request.Description ?? "Pago RealEstateApp",
                ["automatic_payment_methods[enabled]"] = "true"
            };

            using var client = _httpClientFactory?.CreateClient() ?? new HttpClient();
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, StripePaymentIntentsEndpoint)
            {
                Content = new FormUrlEncodedContent(formFields)
            };
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", stripeSecretKey);
            if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
            {
                httpRequest.Headers.TryAddWithoutValidation("Idempotency-Key", request.IdempotencyKey);
            }

            using var httpResponse = await client.SendAsync(httpRequest);
            var body = await httpResponse.Content.ReadAsStringAsync();

            if (!httpResponse.IsSuccessStatusCode)
            {
                _logger.LogError("Stripe PaymentIntent falló con código HTTP {StatusCode}.", (int)httpResponse.StatusCode);
                return new PaymentResponse
                {
                    Success = false,
                    HasError = true,
                    Error = "Error al procesar el pago con la pasarela Stripe.",
                    ProcessedAt = DateTime.UtcNow,
                    Amount = request.Amount
                };
            }

            using var jsonDoc = JsonDocument.Parse(body);
            var txnId = jsonDoc.RootElement.TryGetProperty("id", out var idProp)
                ? idProp.GetString() ?? string.Empty
                : string.Empty;

            return new PaymentResponse
            {
                Success = true,
                TransactionId = txnId,
                Message = "Pago procesado exitosamente vía Stripe.",
                ProcessedAt = DateTime.UtcNow,
                Amount = request.Amount,
                HasError = false
            };
        }

        private async Task<PaymentResponse> ProcessStripeRefundAsync(string transactionId, string stripeSecretKey)
        {
            var formFields = new Dictionary<string, string>
            {
                ["payment_intent"] = transactionId
            };

            using var client = _httpClientFactory?.CreateClient() ?? new HttpClient();
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, StripeRefundsEndpoint)
            {
                Content = new FormUrlEncodedContent(formFields)
            };
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", stripeSecretKey);

            using var httpResponse = await client.SendAsync(httpRequest);
            if (!httpResponse.IsSuccessStatusCode)
            {
                _logger.LogError("Stripe Refund falló con código HTTP {StatusCode} para {TransactionId}.", (int)httpResponse.StatusCode, transactionId);
                return new PaymentResponse
                {
                    Success = false,
                    HasError = true,
                    TransactionId = transactionId,
                    Error = "Error al procesar el reembolso con la pasarela Stripe.",
                    ProcessedAt = DateTime.UtcNow
                };
            }

            return new PaymentResponse
            {
                Success = true,
                TransactionId = transactionId,
                Message = $"Reembolso procesado exitosamente vía Stripe para {transactionId}.",
                ProcessedAt = DateTime.UtcNow,
                HasError = false
            };
        }

        private bool IsNonProductionEnvironment()
        {
            var environment = _configuration?["ASPNETCORE_ENVIRONMENT"];
            if (string.IsNullOrWhiteSpace(environment))
            {
                environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            }

            if (string.IsNullOrWhiteSpace(environment))
            {
                return true;
            }

            return string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase)
                   || string.Equals(environment, "Testing", StringComparison.OrdinalIgnoreCase);
        }

        private string? ResolveStripeSecretKey()
        {
            var configured = _configuration?["Payments:StripeSecretKey"]
                             ?? _configuration?["STRIPE_SECRET_KEY"];
            if (!string.IsNullOrWhiteSpace(configured))
            {
                return configured.Trim();
            }

            var fromEnv = Environment.GetEnvironmentVariable("STRIPE_SECRET_KEY");
            return string.IsNullOrWhiteSpace(fromEnv) ? null : fromEnv.Trim();
        }

        private bool IsDemoModeAllowedInProduction()
        {
            var configured = _configuration?["Payments:AllowDemoModeInProduction"]
                             ?? _configuration?["ALLOW_DEMO_PAYMENTS"];
            if (bool.TryParse(configured, out var parsedConfig))
            {
                return parsedConfig;
            }

            var fromEnv = Environment.GetEnvironmentVariable("ALLOW_DEMO_PAYMENTS");
            return bool.TryParse(fromEnv, out var parsedEnv) && parsedEnv;
        }
    }
}
