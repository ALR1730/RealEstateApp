using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.ViewModels.LeadPipeline;
using RealEstateApp.Core.Domain.Entities;

namespace RealEstateApp.Presentation.WebApi.Controllers.v1
{
    [Authorize(Roles = "Agent")]
    public class LeadsController : BaseApiController
    {
        private readonly ILeadPipelineService _leadService;
        private readonly IPublicIdResolver? _publicIdResolver;

        public LeadsController(
            ILeadPipelineService leadService,
            IPublicIdResolver? publicIdResolver = null)
        {
            _leadService = leadService;
            _publicIdResolver = publicIdResolver;
        }

        /// <summary>
        /// Obtiene todos los leads del agente autenticado.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<LeadPipelineDto>))]
        public async Task<IActionResult> GetAll()
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(agentId)) return Unauthorized();

            var leads = await _leadService.GetAllByAgentAsync(agentId);
            return Ok(leads);
        }

        /// <summary>
        /// Obtiene los leads filtrados por etapa del pipeline.
        /// </summary>
        [HttpGet("stage/{stage}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<LeadPipelineDto>))]
        public async Task<IActionResult> GetByStage(string stage)
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(agentId)) return Unauthorized();

            var leads = await _leadService.GetByStageAsync(agentId, stage);
            return Ok(leads);
        }

        /// <summary>
        /// Obtiene las estadísticas del pipeline Kanban del agente.
        /// </summary>
        [HttpGet("stats")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LeadPipelineStatsDto))]
        public async Task<IActionResult> GetStats()
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(agentId)) return Unauthorized();

            var stats = await _leadService.GetStatsAsync(agentId);
            return Ok(stats);
        }

        /// <summary>
        /// Obtiene un lead por su identificador público opaco (UUIDv7).
        /// </summary>
        [HttpGet("{publicId:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LeadPipelineDto))]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(Guid publicId)
        {
            var (errorResult, lead) = await AuthorizeLeadAccessAsync(publicId);
            if (errorResult != null) return errorResult;

            return Ok(lead);
        }

        /// <summary>
        /// Crea un nuevo lead en el pipeline.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(LeadPipelineDto))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Create([FromBody] CreateLeadRequest request)
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(agentId)) return Unauthorized();

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (request.PropertyPublicId.HasValue && request.PropertyPublicId.Value != Guid.Empty)
            {
                var propertyId = await ResolvePublicIdAsync<Property>(_publicIdResolver, request.PropertyPublicId.Value);
                if (!propertyId.HasValue)
                {
                    return NotFound(new { hasError = true, error = "La propiedad asociada no existe." });
                }

                request.PropertyId = propertyId.Value;
            }

            var lead = await _leadService.CreateAsync(request, agentId);
            return CreatedAtAction(nameof(GetById), new { publicId = lead.PublicId }, lead);
        }

        /// <summary>
        /// Actualiza la información de un lead existente.
        /// </summary>
        [HttpPut("{publicId:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LeadPipelineDto))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Update(Guid publicId, [FromBody] UpdateLeadRequest request)
        {
            var (errorResult, existingLead) = await AuthorizeLeadAccessAsync(publicId);
            if (errorResult != null || existingLead == null) return errorResult!;

            if (request.PropertyPublicId.HasValue && request.PropertyPublicId.Value != Guid.Empty)
            {
                var propertyId = await ResolvePublicIdAsync<Property>(_publicIdResolver, request.PropertyPublicId.Value);
                if (!propertyId.HasValue)
                {
                    return NotFound(new { hasError = true, error = "La propiedad asociada no existe." });
                }

                request.PropertyId = propertyId.Value;
            }

            try
            {
                var lead = await _leadService.UpdateAsync(existingLead.Id, request);
                return Ok(lead);
            }
            catch (RealEstateApp.Core.Domain.Exceptions.NotFoundException ex)
            {
                return NotFound(new { hasError = true, error = ex.Message });
            }
        }

        /// <summary>
        /// Mueve un lead a una nueva etapa del pipeline Kanban.
        /// </summary>
        [HttpPatch("{publicId:guid}/stage")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LeadPipelineDto))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> MoveToStage(Guid publicId, [FromBody] MoveStageRequest request)
        {
            var (errorResult, existingLead) = await AuthorizeLeadAccessAsync(publicId);
            if (errorResult != null || existingLead == null) return errorResult!;

            try
            {
                var lead = await _leadService.MoveToStageAsync(existingLead.Id, request.Stage);
                return Ok(lead);
            }
            catch (RealEstateApp.Core.Domain.Exceptions.NotFoundException ex)
            {
                return NotFound(new { hasError = true, error = ex.Message });
            }
            catch (RealEstateApp.Core.Domain.Exceptions.ValidationException ex)
            {
                return BadRequest(new { hasError = true, error = ex.Message });
            }
        }

        /// <summary>
        /// Actualiza el orden de un lead dentro de su columna.
        /// </summary>
        [HttpPatch("{publicId:guid}/sort-order")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(LeadPipelineDto))]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateSortOrder(Guid publicId, [FromBody] SortOrderRequest request)
        {
            var (errorResult, existingLead) = await AuthorizeLeadAccessAsync(publicId);
            if (errorResult != null || existingLead == null) return errorResult!;

            try
            {
                var lead = await _leadService.UpdateSortOrderAsync(existingLead.Id, request.SortOrder);
                return Ok(lead);
            }
            catch (RealEstateApp.Core.Domain.Exceptions.NotFoundException ex)
            {
                return NotFound(new { hasError = true, error = ex.Message });
            }
        }

        /// <summary>
        /// Elimina un lead del pipeline.
        /// </summary>
        [HttpDelete("{publicId:guid}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid publicId)
        {
            var (errorResult, existingLead) = await AuthorizeLeadAccessAsync(publicId);
            if (errorResult != null || existingLead == null) return errorResult!;

            try
            {
                await _leadService.DeleteAsync(existingLead.Id);
                return NoContent();
            }
            catch (RealEstateApp.Core.Domain.Exceptions.NotFoundException ex)
            {
                return NotFound(new { hasError = true, error = ex.Message });
            }
        }

        private async Task<(IActionResult? ErrorResult, LeadPipelineDto? Lead)> AuthorizeLeadAccessAsync(Guid publicId)
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(agentId))
            {
                return (Unauthorized(), null);
            }

            var id = await ResolvePublicIdAsync<LeadPipeline>(_publicIdResolver, publicId);
            if (!id.HasValue)
            {
                return (NotFound(new { hasError = true, error = "Lead no encontrado." }), null);
            }

            var lead = await _leadService.GetByIdAsync(id.Value);
            if (lead == null)
            {
                return (NotFound(new { hasError = true, error = "Lead no encontrado." }), null);
            }

            if (!string.Equals(lead.AgentId, agentId, StringComparison.Ordinal))
            {
                return (Forbid(), null);
            }

            return (null, lead);
        }

        public class MoveStageRequest
        {
            public string Stage { get; set; } = string.Empty;
        }

        public class SortOrderRequest
        {
            public int SortOrder { get; set; }
        }
    }
}
