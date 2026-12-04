using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.ViewModels.Appointment;
using RealEstateApp.Core.Domain.Entities;

namespace RealEstateApp.Presentation.WebApi.Controllers.v1
{
    [Authorize]
    public class AppointmentsController : BaseApiController
    {
        private readonly IAppointmentService _appointmentService;
        private readonly IPublicIdResolver? _publicIdResolver;

        public AppointmentsController(
            IAppointmentService appointmentService,
            IPublicIdResolver? publicIdResolver = null)
        {
            _appointmentService = appointmentService;
            _publicIdResolver = publicIdResolver;
        }

        /// <summary>
        /// Obtiene las citas del usuario autenticado (Cliente o Agente).
        /// </summary>
        [HttpGet("my-appointments")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<AppointmentViewModel>))]
        public async Task<IActionResult> GetMyAppointmentsAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            if (User.IsInRole("Agent"))
            {
                var appointments = await _appointmentService.GetByAgentIdAsync(userId);
                return Ok(appointments);
            }
            else
            {
                var appointments = await _appointmentService.GetByClienteIdAsync(userId);
                return Ok(appointments);
            }
        }

        /// <summary>
        /// Solicita una nueva cita para visitar un inmueble (Cliente).
        /// </summary>
        [Authorize(Roles = "Client")]
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(AppointmentViewModel))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RequestAppointmentAsync([FromBody] SaveAppointmentViewModel model)
        {
            var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(clientId)) return Unauthorized();

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (model.PropertyPublicId.HasValue && model.PropertyPublicId.Value != Guid.Empty)
            {
                var propertyId = await ResolvePublicIdAsync<Property>(_publicIdResolver, model.PropertyPublicId.Value);
                if (!propertyId.HasValue)
                {
                    return NotFound(new { hasError = true, error = "La propiedad especificada no existe." });
                }

                model.PropertyId = propertyId.Value;
            }

            if (model.PropertyId <= 0)
            {
                return BadRequest(new { hasError = true, error = "La propiedad es requerida." });
            }

            var created = await _appointmentService.RequestAppointmentAsync(model, clientId);
            return Ok(created);
        }

        /// <summary>
        /// Confirma una cita programada (Agente).
        /// </summary>
        [Authorize(Roles = "Agent")]
        [HttpPatch("{publicId:guid}/confirm")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ConfirmAppointmentAsync(Guid publicId, [FromBody] string? notes)
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(agentId)) return Unauthorized();

            var id = await ResolvePublicIdAsync<PropertyAppointment>(_publicIdResolver, publicId);
            if (!id.HasValue)
            {
                return NotFound(new { hasError = true, error = "La cita no existe." });
            }

            await _appointmentService.ConfirmAppointmentAsync(id.Value, agentId, notes);
            return Ok(new { success = true, message = "Cita confirmada exitosamente." });
        }

        /// <summary>
        /// Cancela una cita (Cliente o Agente).
        /// </summary>
        [HttpPatch("{publicId:guid}/cancel")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CancelAppointmentAsync(Guid publicId, [FromBody] string? reason)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var id = await ResolvePublicIdAsync<PropertyAppointment>(_publicIdResolver, publicId);
            if (!id.HasValue)
            {
                return NotFound(new { hasError = true, error = "La cita no existe." });
            }

            await _appointmentService.CancelAppointmentAsync(id.Value, userId, reason);
            return Ok(new { success = true, message = "Cita cancelada." });
        }

        /// <summary>
        /// Marca una cita como realizada / completada (Agente).
        /// </summary>
        [Authorize(Roles = "Agent")]
        [HttpPatch("{publicId:guid}/complete")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CompleteAppointmentAsync(Guid publicId, [FromBody] string? notes)
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(agentId)) return Unauthorized();

            var id = await ResolvePublicIdAsync<PropertyAppointment>(_publicIdResolver, publicId);
            if (!id.HasValue)
            {
                return NotFound(new { hasError = true, error = "La cita no existe." });
            }

            await _appointmentService.CompleteAppointmentAsync(id.Value, agentId, notes);
            return Ok(new { success = true, message = "Cita marcada como completada exitosamente." });
        }
    }
}
