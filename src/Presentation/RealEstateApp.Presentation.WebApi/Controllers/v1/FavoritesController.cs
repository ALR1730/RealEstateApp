using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.ViewModels.Favorite;
using RealEstateApp.Core.Domain.Entities;

namespace RealEstateApp.Presentation.WebApi.Controllers.v1
{
    [Authorize(Roles = "Client")]
    public class FavoritesController : BaseApiController
    {
        private readonly IFavoriteService _favoriteService;
        private readonly IPublicIdResolver? _publicIdResolver;

        public FavoritesController(
            IFavoriteService favoriteService,
            IPublicIdResolver? publicIdResolver = null)
        {
            _favoriteService = favoriteService;
            _publicIdResolver = publicIdResolver;
        }

        /// <summary>
        /// Obtiene el catálogo de favoritos del cliente autenticado.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<FavoriteViewModel>))]
        public async Task<IActionResult> GetAsync()
        {
            var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(clientId)) return Unauthorized();

            var favorites = await _favoriteService.GetByClienteId(clientId);
            return Ok(favorites);
        }

        /// <summary>
        /// Comprueba si una propiedad está marcada como favorita.
        /// </summary>
        [HttpGet("check/{propertyPublicId:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(bool))]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> IsFavoriteAsync(Guid propertyPublicId)
        {
            var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(clientId)) return Unauthorized();

            var propertyId = await ResolvePublicIdAsync<Property>(_publicIdResolver, propertyPublicId);
            if (!propertyId.HasValue)
            {
                return NotFound(new { hasError = true, error = "La propiedad no existe." });
            }

            var isFav = await _favoriteService.IsFavorite(clientId, propertyId.Value);
            return Ok(isFav);
        }

        /// <summary>
        /// Agrega una propiedad al catálogo de favoritos del cliente.
        /// </summary>
        [HttpPost("{propertyPublicId:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> AddFavoriteAsync(Guid propertyPublicId)
        {
            var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(clientId)) return Unauthorized();

            var propertyId = await ResolvePublicIdAsync<Property>(_publicIdResolver, propertyPublicId);
            if (!propertyId.HasValue)
            {
                return NotFound(new { hasError = true, error = "La propiedad no existe." });
            }

            await _favoriteService.AddFavorite(clientId, propertyId.Value);
            return Ok(new { success = true, message = "Propiedad agregada a favoritos." });
        }

        /// <summary>
        /// Remueve una propiedad de los favoritos del cliente.
        /// </summary>
        [HttpDelete("{propertyPublicId:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> RemoveFavoriteAsync(Guid propertyPublicId)
        {
            var clientId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(clientId)) return Unauthorized();

            var propertyId = await ResolvePublicIdAsync<Property>(_publicIdResolver, propertyPublicId);
            if (!propertyId.HasValue)
            {
                return NotFound(new { hasError = true, error = "La propiedad no existe." });
            }

            await _favoriteService.RemoveFavorite(clientId, propertyId.Value);
            return Ok(new { success = true, message = "Propiedad removida de favoritos." });
        }
    }
}
