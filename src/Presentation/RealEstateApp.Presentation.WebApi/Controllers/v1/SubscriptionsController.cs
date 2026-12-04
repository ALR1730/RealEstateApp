using System;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RealEstateApp.Core.Application.DTOs.Payment;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.ViewModels.Subscription;
using RealEstateApp.Core.Domain.Entities;

namespace RealEstateApp.Presentation.WebApi.Controllers.v1
{
    public class SubscriptionsController : BaseApiController
    {
        public const string IdempotencyHeaderName = "Idempotency-Key";
        private const string UpgradeRoute = "POST /api/v1/subscriptions/upgrade";
        private const int MaxIdempotencyKeyLength = 128;

        private static readonly Regex SafeIdempotencyKeyRegex = new("^[a-zA-Z0-9._:-]+$", RegexOptions.Compiled);
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly ISubscriptionService _subscriptionService;
        private readonly IIdempotencyService? _idempotencyService;
        private readonly IPaymentService? _paymentService;
        private readonly IPublicIdResolver? _publicIdResolver;

        public SubscriptionsController(
            ISubscriptionService subscriptionService,
            IIdempotencyService? idempotencyService = null,
            IPaymentService? paymentService = null,
            IPublicIdResolver? publicIdResolver = null)
        {
            _subscriptionService = subscriptionService;
            _idempotencyService = idempotencyService;
            _paymentService = paymentService;
            _publicIdResolver = publicIdResolver;
        }

        /// <summary>
        /// Obtiene todos los planes de suscripción disponibles.
        /// </summary>
        [HttpGet("plans")]
        [AllowAnonymous]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPlans()
        {
            var plans = await _subscriptionService.GetAvailablePlansAsync();
            return Ok(plans);
        }

        /// <summary>
        /// Obtiene la suscripción actual del agente autenticado.
        /// </summary>
        [HttpGet("my-subscription")]
        [Authorize(Roles = "Agent")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMySubscription()
        {
            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var current = await _subscriptionService.GetCurrentSubscriptionByAgentIdAsync(userId);
            return Ok(current);
        }

        /// <summary>
        /// Actualiza / compra un plan de suscripción para el agente con soporte de Idempotency-Key.
        /// </summary>
        [HttpPost("upgrade")]
        [Authorize(Roles = "Agent")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Upgrade([FromBody] UpgradeSubscriptionRequest request)
        {
            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var idempotencyKey = ReadValidIdempotencyKey();
            if (idempotencyKey == null)
            {
                return BadRequest(new
                {
                    hasError = true,
                    error = $"La cabecera '{IdempotencyHeaderName}' es obligatoria y debe tener un formato válido (máx. {MaxIdempotencyKeyLength} caracteres)."
                });
            }

            var resolvedPlanId = request.PlanId;
            if (request.PlanPublicId.HasValue && request.PlanPublicId.Value != Guid.Empty)
            {
                var planInternalId = await ResolvePublicIdAsync<SubscriptionPlan>(_publicIdResolver, request.PlanPublicId.Value);
                if (!planInternalId.HasValue)
                {
                    return BadRequest(new { hasError = true, error = "Plan seleccionado inválido." });
                }

                resolvedPlanId = planInternalId.Value;
            }

            if (resolvedPlanId <= 0)
            {
                return BadRequest(new { hasError = true, error = "Plan seleccionado inválido." });
            }

            string? requestHash = null;
            if (_idempotencyService != null)
            {
                var canonicalRequest = JsonSerializer.Serialize(new
                {
                    userId,
                    planId = resolvedPlanId,
                    paymentMethodId = request.PaymentMethodId ?? string.Empty
                }, JsonOptions);

                requestHash = _idempotencyService.ComputeRequestHash(canonicalRequest);

                var cached = await _idempotencyService.TryGetAsync(idempotencyKey, userId, UpgradeRoute, requestHash);
                if (cached.Found)
                {
                    if (cached.HasPayloadConflict)
                    {
                        return Conflict(new
                        {
                            hasError = true,
                            error = "La clave de idempotencia ya fue utilizada con un payload diferente."
                        });
                    }

                    return new ContentResult
                    {
                        StatusCode = cached.StatusCode > 0 ? cached.StatusCode : StatusCodes.Status200OK,
                        ContentType = "application/json; charset=utf-8",
                        Content = cached.ResponsePayload
                    };
                }
            }

            var plan = await _subscriptionService.GetPlanByIdAsync(resolvedPlanId);
            if (plan == null || !plan.IsActive)
            {
                return BadRequest(new { hasError = true, error = "Plan seleccionado inválido o inactivo." });
            }

            if (plan.MonthlyPrice > 0 && _paymentService != null)
            {
                var paymentResult = await _paymentService.ProcessPaymentAsync(new PaymentRequest
                {
                    Amount = plan.MonthlyPrice,
                    Currency = "DOP",
                    Description = $"Suscripción al plan {plan.Name}",
                    ClienteId = userId,
                    PropertyId = 1,
                    IdempotencyKey = idempotencyKey
                });

                if (!paymentResult.Success || paymentResult.HasError)
                {
                    return BadRequest(new
                    {
                        hasError = true,
                        error = paymentResult.Error ?? "No se pudo procesar el pago del plan seleccionado."
                    });
                }
            }

            var success = await _subscriptionService.SubscribeAgentAsync(userId, resolvedPlanId);
            if (!success)
            {
                return BadRequest(new { hasError = true, error = "No se pudo procesar la suscripción al plan." });
            }

            var currentSub = await _subscriptionService.GetCurrentSubscriptionByAgentIdAsync(userId);
            var responseBody = new { success = true, subscription = currentSub, message = "¡Suscripción actualizada exitosamente!" };
            var serializedResponse = JsonSerializer.Serialize(responseBody, JsonOptions);

            if (_idempotencyService != null && requestHash != null)
            {
                await _idempotencyService.SaveAsync(
                    idempotencyKey,
                    userId,
                    UpgradeRoute,
                    requestHash,
                    StatusCodes.Status200OK,
                    serializedResponse);
            }

            return new ContentResult
            {
                StatusCode = StatusCodes.Status200OK,
                ContentType = "application/json; charset=utf-8",
                Content = serializedResponse
            };
        }

        private string? ReadValidIdempotencyKey()
        {
            if (HttpContext?.Request?.Headers == null ||
                !HttpContext.Request.Headers.TryGetValue(IdempotencyHeaderName, out var values))
            {
                return null;
            }

            var rawKey = values.ToString().Trim();
            if (string.IsNullOrWhiteSpace(rawKey) ||
                rawKey.Length > MaxIdempotencyKeyLength ||
                !SafeIdempotencyKeyRegex.IsMatch(rawKey))
            {
                return null;
            }

            return rawKey;
        }

        public class UpgradeSubscriptionRequest
        {
            public int PlanId { get; set; }
            public Guid? PlanPublicId { get; set; }
            public string? PaymentMethodId { get; set; }
        }

        /// <summary>
        /// Configura el porcentaje de comisión (%) del plan (administrador).
        /// </summary>
        [HttpPatch("plans/{publicId:guid}/commission")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdatePlanCommission(Guid publicId, [FromBody] UpdateCommissionRequest request)
        {
            if (request.Percentage < 0 || request.Percentage > 100)
            {
                return BadRequest(new { hasError = true, error = "El porcentaje de comisión debe estar entre 0 y 100." });
            }

            var planId = await ResolvePublicIdAsync<SubscriptionPlan>(_publicIdResolver, publicId);
            if (!planId.HasValue)
            {
                return NotFound(new { hasError = true, error = "Plan no encontrado." });
            }

            var updated = await _subscriptionService.UpdatePlanCommissionPercentageAsync(planId.Value, request.Percentage);
            if (!updated)
            {
                return BadRequest(new { hasError = true, error = "Plan no encontrado." });
            }

            return Ok(new { success = true, message = "Porcentaje de comisión actualizado. Se aplica a los nuevos cierres de venta." });
        }

        public class UpdateCommissionRequest
        {
            public decimal Percentage { get; set; }
        }

        // ==================== CRUD de planes (Administrador) ====================

        /// <summary>
        /// Obtiene todos los planes de suscripción (activos e inactivos) para el administrador.
        /// </summary>
        [HttpGet("admin/plans")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAllPlans()
        {
            return Ok(await _subscriptionService.GetAllPlansAsync());
        }

        /// <summary>
        /// Obtiene un plan de suscripción por su identificador público opaco (administrador).
        /// </summary>
        [HttpGet("admin/plans/{publicId:guid}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPlan(Guid publicId)
        {
            var planId = await ResolvePublicIdAsync<SubscriptionPlan>(_publicIdResolver, publicId);
            if (!planId.HasValue)
            {
                return NotFound(new { hasError = true, error = "Plan no encontrado." });
            }

            var plan = await _subscriptionService.GetPlanByIdAsync(planId.Value);
            if (plan == null)
            {
                return NotFound(new { hasError = true, error = "Plan no encontrado." });
            }
            return Ok(plan);
        }

        /// <summary>
        /// Crea un nuevo plan de suscripción (administrador).
        /// </summary>
        [HttpPost("admin/plans")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CreatePlan([FromBody] SaveSubscriptionPlanViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Name) || model.MonthlyPrice < 0)
            {
                return BadRequest(new { hasError = true, error = "El plan debe incluir un nombre y un precio mensual válido." });
            }

            var created = await _subscriptionService.CreatePlanAsync(model);
            if (created == null)
            {
                return BadRequest(new { hasError = true, error = "No se pudo crear el plan de suscripción." });
            }

            return Ok(new { success = true, plan = created, message = "Plan de suscripción creado exitosamente." });
        }

        /// <summary>
        /// Actualiza un plan de suscripción existente (administrador).
        /// </summary>
        [HttpPut("admin/plans/{publicId:guid}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdatePlan(Guid publicId, [FromBody] SaveSubscriptionPlanViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Name) || model.MonthlyPrice < 0)
            {
                return BadRequest(new { hasError = true, error = "El plan debe incluir un nombre y un precio mensual válido." });
            }

            var planId = await ResolvePublicIdAsync<SubscriptionPlan>(_publicIdResolver, publicId);
            if (!planId.HasValue)
            {
                return NotFound(new { hasError = true, error = "Plan no encontrado." });
            }

            var updated = await _subscriptionService.UpdatePlanAsync(planId.Value, model);
            if (updated == null)
            {
                return NotFound(new { hasError = true, error = "Plan no encontrado." });
            }

            return Ok(new { success = true, plan = updated, message = "Plan de suscripción actualizado exitosamente." });
        }

        /// <summary>
        /// Activa o desactiva un plan de suscripción (administrador).
        /// </summary>
        [HttpPatch("admin/plans/{publicId:guid}/active")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SetPlanActive(Guid publicId, [FromBody] SetPlanActiveRequest request)
        {
            var planId = await ResolvePublicIdAsync<SubscriptionPlan>(_publicIdResolver, publicId);
            if (!planId.HasValue)
            {
                return NotFound(new { hasError = true, error = "Plan no encontrado." });
            }

            var updated = await _subscriptionService.SetPlanActiveAsync(planId.Value, request.IsActive);
            if (!updated)
            {
                return NotFound(new { hasError = true, error = "Plan no encontrado." });
            }

            return Ok(new { success = true, isActive = request.IsActive, message = request.IsActive ? "Plan activado." : "Plan desactivado." });
        }

        public class SetPlanActiveRequest
        {
            public bool IsActive { get; set; }
        }

        /// <summary>
        /// Elimina un plan de suscripción sin agentes suscritos (administrador).
        /// </summary>
        [HttpDelete("admin/plans/{publicId:guid}")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> DeletePlan(Guid publicId)
        {
            var planId = await ResolvePublicIdAsync<SubscriptionPlan>(_publicIdResolver, publicId);
            if (!planId.HasValue)
            {
                return NotFound(new { hasError = true, error = "Plan no encontrado." });
            }

            var plan = await _subscriptionService.GetPlanByIdAsync(planId.Value);
            if (plan == null)
            {
                return NotFound(new { hasError = true, error = "Plan no encontrado." });
            }

            var deleted = await _subscriptionService.DeletePlanAsync(planId.Value);
            if (!deleted)
            {
                return Conflict(new { hasError = true, error = "No se puede eliminar un plan con agentes suscritos. Desactívalo en su lugar." });
            }

            return Ok(new { success = true, message = "Plan de suscripción eliminado." });
        }
    }
}
