using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using RealEstateApp.Core.Application.DTOs.Document;

namespace RealEstateApp.Core.Application.Interfaces.Services
{
    public interface IPropertyDocumentService
    {
        /// <summary>
        /// Sube un documento legal asociado a una propiedad.
        /// </summary>
        Task<PropertyDocumentResponse> UploadAsync(
            int propertyId,
            string documentType,
            string uploadedBy,
            Stream fileStream,
            string fileName,
            string contentType);

        /// <summary>
        /// Documentos de una propiedad (Agente propietario o Administrador).
        /// </summary>
        Task<List<PropertyDocumentResponse>> GetByPropertyIdAsync(int propertyId, string currentUserId, bool isAdmin);

        /// <summary>
        /// Todos los documentos del sistema (Administrador).
        /// </summary>
        Task<List<PropertyDocumentResponse>> GetAllAsync();

        /// <summary>
        /// Elimina un documento (el agente que lo subió / propietario de la propiedad, o el Admin).
        /// </summary>
        Task DeleteAsync(int documentId, string currentUserId, bool isAdmin);

        /// <summary>
        /// Genera una URL prefirmada temporal (TTL <= 15 min) verificando pertenencia BOLA/IDOR.
        /// </summary>
        Task<string> GetDownloadUrlAsync(int documentId, string currentUserId, bool isAdmin);
    }
}