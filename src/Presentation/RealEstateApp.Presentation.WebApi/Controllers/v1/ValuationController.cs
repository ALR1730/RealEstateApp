using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.ViewModels.Valuation;
using RealEstateApp.Core.Domain.Entities;

namespace RealEstateApp.Presentation.WebApi.Controllers.v1
{
    public class ValuationController : BaseApiController
    {
        private readonly IPropertyValuationService _valuationService;
        private readonly IPublicIdResolver? _publicIdResolver;

        public ValuationController(
            IPropertyValuationService valuationService,
            IPublicIdResolver? publicIdResolver = null)
        {
            _valuationService = valuationService;
            _publicIdResolver = publicIdResolver;
        }

        /// <summary>
        /// Calcula la valuación automatizada (AVM) de una propiedad basándose en comparables.
        /// </summary>
        [Authorize(Roles = "Agent,Admin")]
        [HttpGet("properties/{propertyPublicId:guid}/valuation")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ValuationResultDto))]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CalculateValuation(Guid propertyPublicId, [FromQuery] decimal searchRadiusKm = 5.0m)
        {
            var propertyId = await ResolvePublicIdAsync<Property>(_publicIdResolver, propertyPublicId);
            if (!propertyId.HasValue)
            {
                return NotFound(new { hasError = true, error = "La propiedad especificada no existe." });
            }

            try
            {
                var result = await _valuationService.CalculateValuationAsync(propertyId.Value, searchRadiusKm);
                return Ok(result);
            }
            catch (RealEstateApp.Core.Domain.Exceptions.NotFoundException ex)
            {
                return NotFound(new { hasError = true, error = ex.Message });
            }
        }

        /// <summary>
        /// Obtiene la última valuación almacenada de una propiedad.
        /// </summary>
        [Authorize(Roles = "Agent,Admin")]
        [HttpGet("properties/{propertyPublicId:guid}/valuation/last")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ValuationResultDto))]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetLastValuation(Guid propertyPublicId)
        {
            var propertyId = await ResolvePublicIdAsync<Property>(_publicIdResolver, propertyPublicId);
            if (!propertyId.HasValue)
            {
                return NotFound(new { hasError = true, error = "La propiedad especificada no existe." });
            }

            var result = await _valuationService.GetLastValuationAsync(propertyId.Value);
            if (result == null)
            {
                return NoContent();
            }
            return Ok(result);
        }
    }
}
