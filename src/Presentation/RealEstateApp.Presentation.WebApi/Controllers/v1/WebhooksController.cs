using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RealEstateApp.Core.Application.Interfaces.Services;

namespace RealEstateApp.Presentation.WebApi.Controllers.v1
{
    [ApiController]
    [Route("api/v1/webhooks")]
    public class WebhooksController : ControllerBase
    {
        public const string IdempotencyHeaderName = "Idempotency-Key";
        public const string StripeSignatureHeaderName = "Stripe-Signature";
        public const string GenericSignatureHeaderName = "X-Webhook-Signature";

        private const int MaxPayloadBytes = 262_144;
        private const int MaxIdempotencyKeyLength = 128;

        private static readonly Regex SafeKeyRegex = new("^[a-zA-Z0-9._:-]+$", RegexOptions.Compiled);
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly IWebhookSignatureVerifier _signatureVerifier;
        private readonly IIdempotencyService _idempotencyService;
        private readonly ILogger<WebhooksController> _logger;

        public WebhooksController(
            IWebhookSignatureVerifier signatureVerifier,
            IIdempotencyService idempotencyService,
            ILogger<WebhooksController>? logger = null)
        {
            _signatureVerifier = signatureVerifier;
            _idempotencyService = idempotencyService;
            _logger = logger ?? NullLogger<WebhooksController>.Instance;
        }

        [HttpPost("{provider}")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> ReceiveAsync(string provider, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(provider))
            {
                return BadRequest(new { hasError = true, error = "Proveedor webhook requerido." });
            }

            var normalizedProvider = provider.Trim().ToLowerInvariant();
            if (normalizedProvider != "stripe" && normalizedProvider != "generic")
            {
                return BadRequest(new { hasError = true, error = "Proveedor webhook no soportado." });
            }

            var (rawBody, payloadTooLarge) = await ReadRawBodyAsync(cancellationToken);
            if (payloadTooLarge)
            {
                return StatusCode(StatusCodes.Status413PayloadTooLarge, new
                {
                    hasError = true,
                    error = "El cuerpo del webhook excede el tamaño máximo permitido."
                });
            }

            var signatureHeaderName = normalizedProvider == "stripe"
                ? StripeSignatureHeaderName
                : GenericSignatureHeaderName;

            var signatureHeader = Request.Headers.TryGetValue(signatureHeaderName, out var sigValues)
                ? sigValues.ToString()
                : null;

            if (!_signatureVerifier.VerifySignature(provider, rawBody, signatureHeader))
            {
                _logger.LogWarning("Firma inválida en webhook para proveedor {Provider}.", normalizedProvider);
                return Unauthorized(new { hasError = true, error = "Firma criptográfica de webhook inválida." });
            }

            var eventKey = ResolveEventIdempotencyKey(rawBody);
            if (eventKey == null)
            {
                return BadRequest(new
                {
                    hasError = true,
                    error = $"Clave idempotente '{IdempotencyHeaderName}' o propiedad JSON 'id' inválida o ausente."
                });
            }

            var route = $"POST /api/v1/webhooks/{normalizedProvider}";
            var scopeUser = $"webhook:{normalizedProvider}";
            var requestHash = _idempotencyService.ComputeRequestHash(rawBody);

            var cached = await _idempotencyService.TryGetAsync(eventKey, scopeUser, route, requestHash);
            if (cached.Found)
            {
                if (cached.HasPayloadConflict)
                {
                    return Conflict(new
                    {
                        hasError = true,
                        error = "Evento webhook duplicado con carga útil diferente."
                    });
                }

                return new ContentResult
                {
                    StatusCode = cached.StatusCode > 0 ? cached.StatusCode : StatusCodes.Status200OK,
                    ContentType = "application/json; charset=utf-8",
                    Content = cached.ResponsePayload
                };
            }

            var responsePayload = JsonSerializer.Serialize(new
            {
                received = true,
                provider = normalizedProvider,
                eventId = eventKey
            }, JsonOptions);

            await _idempotencyService.SaveAsync(
                eventKey,
                scopeUser,
                route,
                requestHash,
                StatusCodes.Status200OK,
                responsePayload);

            _logger.LogInformation(
                "Webhook procesado exitosamente. Provider: {Provider}, EventId: {EventId}.",
                normalizedProvider,
                eventKey);

            return new ContentResult
            {
                StatusCode = StatusCodes.Status200OK,
                ContentType = "application/json; charset=utf-8",
                Content = responsePayload
            };
        }

        private async Task<(string Body, bool TooLarge)> ReadRawBodyAsync(CancellationToken cancellationToken)
        {
            using var buffer = new MemoryStream();
            var chunk = new byte[8192];
            int read;
            while ((read = await Request.Body.ReadAsync(chunk, cancellationToken)) > 0)
            {
                if (buffer.Length + read > MaxPayloadBytes)
                {
                    return (string.Empty, true);
                }

                buffer.Write(chunk, 0, read);
            }

            return (Encoding.UTF8.GetString(buffer.ToArray()), false);
        }

        private string? ResolveEventIdempotencyKey(string rawBody)
        {
            if (Request.Headers.TryGetValue(IdempotencyHeaderName, out var headerValues))
            {
                var headerKey = headerValues.ToString().Trim();
                return IsValidKey(headerKey) ? headerKey : null;
            }

            if (string.IsNullOrWhiteSpace(rawBody))
            {
                return null;
            }

            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                    doc.RootElement.TryGetProperty("id", out var idProp) &&
                    idProp.ValueKind == JsonValueKind.String)
                {
                    var jsonId = idProp.GetString()?.Trim();
                    return IsValidKey(jsonId) ? jsonId : null;
                }
            }
            catch (JsonException)
            {
                return null;
            }

            return null;
        }

        private static bool IsValidKey(string? key) =>
            !string.IsNullOrWhiteSpace(key)
            && key.Length <= MaxIdempotencyKeyLength
            && SafeKeyRegex.IsMatch(key);
    }
}
