using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.ViewModels.Document;
using RealEstateApp.Core.Domain.Entities;
using RealEstateApp.Core.Domain.Exceptions;

namespace RealEstateApp.Presentation.WebApi.Controllers.v1
{
    [Authorize(Roles = "Agent,Admin")]
    public class DocumentsController : BaseApiController
    {
        private readonly IPropertyDocumentService _documentService;
        private readonly IPublicIdResolver? _publicIdResolver;

        public DocumentsController(
            IPropertyDocumentService documentService,
            IPublicIdResolver? publicIdResolver = null)
        {
            _documentService = documentService;
            _publicIdResolver = publicIdResolver;
        }

        /// <summary>
        /// Sube un documento legal asociado a una propiedad (Agente propietario).
        /// </summary>
        [HttpPost]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Upload([FromForm] UploadDocumentRequest request)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

            if (request.File == null || request.File.Length == 0)
            {
                return BadRequest(new { hasError = true, error = "Debe seleccionar un archivo." });
            }

            var targetPropertyId = request.PropertyId;
            if (request.PropertyPublicId.HasValue && request.PropertyPublicId.Value != Guid.Empty)
            {
                var resolvedId = await ResolvePublicIdAsync<Property>(_publicIdResolver, request.PropertyPublicId.Value);
                if (!resolvedId.HasValue)
                {
                    return NotFound(new { hasError = true, error = "La propiedad no existe." });
                }

                targetPropertyId = resolvedId.Value;
            }

            using var stream = request.File.OpenReadStream();
            var doc = await _documentService.UploadAsync(
                targetPropertyId,
                request.DocumentType,
                currentUserId,
                stream,
                request.File.FileName,
                request.File.ContentType);

            return Ok(new { success = true, message = "Documento subido exitosamente.", document = doc });
        }

        /// <summary>
        /// Documentos de una propiedad (Agente propietario o Administrador).
        /// </summary>
        [HttpGet("property/{propertyPublicId:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetByProperty(Guid propertyPublicId)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

            var propertyId = await ResolvePublicIdAsync<Property>(_publicIdResolver, propertyPublicId);
            if (!propertyId.HasValue)
            {
                return NotFound(new { hasError = true, error = "La propiedad no existe." });
            }

            var isAdmin = User.IsInRole("Admin");

            try
            {
                var documents = await _documentService.GetByPropertyIdAsync(propertyId.Value, currentUserId, isAdmin);
                return Ok(documents);
            }
            catch (ValidationException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { hasError = true, error = ex.Message });
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { hasError = true, error = ex.Message });
            }
        }

        /// <summary>
        /// Todos los documentos del sistema (Administrador).
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            var documents = await _documentService.GetAllAsync();
            return Ok(documents);
        }

        /// <summary>
        /// Obtiene una URL prefirmada temporal (máximo 15 minutos) para descargar un documento privado.
        /// </summary>
        [HttpGet("{publicId:guid}/download-url")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetDownloadUrl(Guid publicId)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

            var documentId = await ResolvePublicIdAsync<PropertyDocument>(_publicIdResolver, publicId);
            if (!documentId.HasValue)
            {
                return NotFound(new { hasError = true, error = "El documento no existe" });
            }

            var isAdmin = User.IsInRole("Admin");

            try
            {
                var url = await _documentService.GetDownloadUrlAsync(documentId.Value, currentUserId, isAdmin);
                return Ok(new { url, expiresInSeconds = 900 });
            }
            catch (ValidationException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { hasError = true, error = ex.Message });
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { hasError = true, error = ex.Message });
            }
        }

        /// <summary>
        /// Elimina un documento (el agente que lo subió / propietario, o el Administrador).
        /// </summary>
        [HttpDelete("{publicId:guid}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Delete(Guid publicId)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();

            var documentId = await ResolvePublicIdAsync<PropertyDocument>(_publicIdResolver, publicId);
            if (!documentId.HasValue)
            {
                return NotFound(new { hasError = true, error = "El documento no existe" });
            }

            var isAdmin = User.IsInRole("Admin");

            try
            {
                await _documentService.DeleteAsync(documentId.Value, currentUserId, isAdmin);
                return Ok(new { success = true, message = "Documento eliminado exitosamente." });
            }
            catch (ValidationException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { hasError = true, error = ex.Message });
            }
            catch (NotFoundException ex)
            {
                return NotFound(new { hasError = true, error = ex.Message });
            }
        }

        public class UploadDocumentRequest
        {
            public int PropertyId { get; set; }
            public Guid? PropertyPublicId { get; set; }
            public string DocumentType { get; set; } = string.Empty;
            public IFormFile? File { get; set; }
        }
    }
}