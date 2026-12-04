using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.ViewModels.Offer;
using RealEstateApp.Core.Domain.Entities;

namespace RealEstateApp.Presentation.WebApi.Controllers.v1
{
    [Authorize]
    public class OffersController : BaseApiController
    {
        private readonly IOfferService _offerService;
        private readonly IPropertyService _propertyService;
        private readonly IPublicIdResolver? _publicIdResolver;

        public OffersController(
            IOfferService offerService,
            IPropertyService propertyService,
            IPublicIdResolver? publicIdResolver = null)
        {
            _offerService = offerService;
            _propertyService = propertyService;
            _publicIdResolver = publicIdResolver;
        }

        /// <summary>
        /// Obtiene el listado de ofertas realizadas por el cliente autenticado.
        /// </summary>
        [Authorize(Roles = "Client")]
        [HttpGet("my-offers")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<OfferViewModel>))]
        public async Task<IActionResult> GetMyOffersAsync()
        {
            var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(clientId)) return Unauthorized();

            var offers = await _offerService.GetByClienteId(clientId);
            return Ok(offers);
        }

        /// <summary>
        /// Obtiene el listado de ofertas recibidas en las propiedades del agente autenticado.
        /// </summary>
        [Authorize(Roles = "Agent,Owner")]
        [HttpGet("received")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<OfferViewModel>))]
        public async Task<IActionResult> GetReceivedOffersAsync()
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(agentId)) return Unauthorized();

            var agentProperties = await _propertyService.GetByAgentId(agentId);
            var propertyIds = agentProperties.ConvertAll(p => p.Id);
            var offers = await _offerService.GetByPropertyIds(propertyIds);
            return Ok(offers);
        }

        /// <summary>
        /// Envía una nueva oferta económica para una propiedad (Cliente).
        /// </summary>
        [Authorize(Roles = "Client")]
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(SaveOfferViewModel))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> MakeOfferAsync([FromBody] SaveOfferViewModel model)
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
                    return NotFound(new { hasError = true, error = "La propiedad no existe." });
                }

                model.PropertyId = propertyId.Value;
            }

            if (model.PropertyId <= 0)
            {
                return BadRequest(new { hasError = true, error = "Debe indicar una propiedad válida." });
            }

            var created = await _offerService.Add(model, clientId);
            return Ok(created);
        }

        /// <summary>
        /// Acepta una oferta económica y ejecuta la regla atómica de cierre en cascada (Agente).
        /// Marca la propiedad como "Vendida" y rechaza automáticamente las demás ofertas pendientes.
        /// </summary>
        [Authorize(Roles = "Agent,Owner")]
        [HttpPost("{publicId:guid}/accept")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> AcceptOfferAsync(Guid publicId)
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(agentId)) return Unauthorized();

            var id = await ResolvePublicIdAsync<Offer>(_publicIdResolver, publicId);
            if (!id.HasValue)
            {
                return NotFound(new { hasError = true, error = "La oferta no existe." });
            }

            await _offerService.AcceptOffer(id.Value, agentId);
            return Ok(new { success = true, message = "Oferta aceptada. La propiedad ha sido marcada como Vendida y las demás ofertas fueron rechazadas automáticamente." });
        }

        /// <summary>
        /// Rechaza una oferta económica individual (Agente).
        /// </summary>
        [Authorize(Roles = "Agent,Owner")]
        [HttpPost("{publicId:guid}/reject")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RejectOfferAsync(Guid publicId)
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(agentId)) return Unauthorized();

            var id = await ResolvePublicIdAsync<Offer>(_publicIdResolver, publicId);
            if (!id.HasValue)
            {
                return NotFound(new { hasError = true, error = "La oferta no existe." });
            }

            await _offerService.RejectOffer(id.Value, agentId);
            return Ok(new { success = true, message = "Oferta rechazada exitosamente." });
        }

        /// <summary>
        /// Envía una contra-oferta al cliente con un monto y mensaje alternativo (Agente).
        /// </summary>
        [Authorize(Roles = "Agent,Owner")]
        [HttpPost("{publicId:guid}/counter-offer")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> CounterOfferAsync(Guid publicId, [FromBody] CounterOfferRequest model)
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(agentId)) return Unauthorized();

            if (model.CounterAmount <= 0)
            {
                return BadRequest(new { hasError = true, error = "El monto de la contra-oferta debe ser mayor a cero." });
            }

            var id = await ResolvePublicIdAsync<Offer>(_publicIdResolver, publicId);
            if (!id.HasValue)
            {
                return NotFound(new { hasError = true, error = "La oferta no existe." });
            }

            await _offerService.CounterOffer(id.Value, model.CounterAmount, model.CounterMessage, agentId);
            return Ok(new { success = true, message = "Contra-oferta enviada exitosamente al cliente." });
        }

        /// <summary>
        /// Permite al cliente aceptar la contra-oferta enviada por el agente (Cliente).
        /// Ejecuta la regla atómica de venta.
        /// </summary>
        [Authorize(Roles = "Client")]
        [HttpPost("{publicId:guid}/accept-counter")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> AcceptCounterOfferAsync(Guid publicId)
        {
            var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(clientId)) return Unauthorized();

            var id = await ResolvePublicIdAsync<Offer>(_publicIdResolver, publicId);
            if (!id.HasValue)
            {
                return NotFound(new { hasError = true, error = "La oferta no existe." });
            }

            await _offerService.AcceptCounterOffer(id.Value, clientId);
            return Ok(new { success = true, message = "Contra-oferta aceptada. La propiedad ha sido marcada como Vendida." });
        }

        /// <summary>
        /// Permite al cliente rechazar la contra-oferta del agente (Cliente).
        /// </summary>
        [Authorize(Roles = "Client")]
        [HttpPost("{publicId:guid}/reject-counter")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RejectCounterOfferAsync(Guid publicId)
        {
            var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(clientId)) return Unauthorized();

            var id = await ResolvePublicIdAsync<Offer>(_publicIdResolver, publicId);
            if (!id.HasValue)
            {
                return NotFound(new { hasError = true, error = "La oferta no existe." });
            }

            await _offerService.RejectCounterOffer(id.Value, clientId);
            return Ok(new { success = true, message = "Contra-oferta rechazada." });
        }

        public class CounterOfferRequest
        {
            public decimal CounterAmount { get; set; }
            public string? CounterMessage { get; set; }
        }
    }
}
