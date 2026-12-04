using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.ViewModels.Chat;
using RealEstateApp.Core.Domain.Entities;

namespace RealEstateApp.Presentation.WebApi.Controllers.v1
{
    [Authorize]
    public class ChatsController : BaseApiController
    {
        private readonly IChatService _chatService;
        private readonly IPublicIdResolver? _publicIdResolver;

        public ChatsController(
            IChatService chatService,
            IPublicIdResolver? publicIdResolver = null)
        {
            _chatService = chatService;
            _publicIdResolver = publicIdResolver;
        }

        /// <summary>
        /// Obtiene todas las conversaciones / hilos de chat del usuario autenticado.
        /// </summary>
        [HttpGet("conversations")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<ChatViewModel>))]
        public async Task<IActionResult> GetConversationsAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var chats = await _chatService.GetUserChats(userId);
            return Ok(chats);
        }

        /// <summary>
        /// Obtiene el hilo de mensajes para una propiedad específica entre cliente y agente.
        /// </summary>
        [HttpGet("thread")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<ChatViewModel>))]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetThreadAsync(
            [FromQuery] string clientId,
            [FromQuery] string agentId,
            [FromQuery] int? propertyId,
            [FromQuery] Guid? propertyPublicId = null)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            // Protección BOLA/IDOR (OWASP API1): solo los participantes del hilo pueden leerlo.
            // Un usuario que no sea ni clientId ni agentId no tiene acceso a esta conversación.
            var isParticipant = userId == clientId || userId == agentId;
            var isAdminOrDeveloper = User.IsInRole("Admin") || User.IsInRole("Developer");
            if (!isParticipant && !isAdminOrDeveloper)
            {
                return Forbid();
            }

            var resolvedPropertyId = propertyId;
            if (propertyPublicId.HasValue && propertyPublicId.Value != Guid.Empty)
            {
                var resolved = await ResolvePublicIdAsync<Property>(_publicIdResolver, propertyPublicId.Value);
                if (!resolved.HasValue)
                {
                    return NotFound(new { hasError = true, error = "La propiedad especificada no existe." });
                }

                resolvedPropertyId = resolved.Value;
            }

            var messages = await _chatService.GetChatThread(clientId, agentId, resolvedPropertyId, userId);
            return Ok(messages);
        }

        /// <summary>
        /// Envía un mensaje de chat vía REST.
        /// </summary>
        [HttpPost("send")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> SendMessageAsync([FromBody] SaveChatViewModel model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (model.PropertyPublicId.HasValue && model.PropertyPublicId.Value != Guid.Empty)
            {
                var resolved = await ResolvePublicIdAsync<Property>(_publicIdResolver, model.PropertyPublicId.Value);
                if (!resolved.HasValue)
                {
                    return NotFound(new { hasError = true, error = "La propiedad especificada no existe." });
                }

                model.PropertyId = resolved.Value;
            }

            await _chatService.SendMessage(model, userId);
            return Ok(new { success = true, message = "Mensaje enviado." });
        }
    }
}
