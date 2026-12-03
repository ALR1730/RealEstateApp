using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using RealEstateApp.Core.Application.Interfaces.Repositories;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.ViewModels.Document;
using RealEstateApp.Core.Domain.Constants;
using RealEstateApp.Core.Domain.Entities;
using RealEstateApp.Core.Domain.Exceptions;

namespace RealEstateApp.Core.Application.Services
{
    /// <summary>
    /// Gestión de documentos legales de propiedades (Ítem 2.6).
    /// El agente sube la documentación; el agente propietario y el administrador la consultan.
    /// </summary>
    public class PropertyDocumentService : IPropertyDocumentService
    {
        private const string ContainerName = "property-documents";

        private readonly IPropertyDocumentRepository _documentRepository;
        private readonly IPropertyRepository _propertyRepository;
        private readonly IFileStorageService _fileStorageService;
        private readonly IAccountService _accountService;
        private readonly IFileValidationService _fileValidationService;

        public PropertyDocumentService(
            IPropertyDocumentRepository documentRepository,
            IPropertyRepository propertyRepository,
            IFileStorageService fileStorageService,
            IAccountService accountService,
            IFileValidationService? fileValidationService = null)
        {
            _documentRepository = documentRepository;
            _propertyRepository = propertyRepository;
            _fileStorageService = fileStorageService;
            _accountService = accountService;
            _fileValidationService = fileValidationService ?? new FileValidationService();
        }

        public async Task<PropertyDocumentViewModel> UploadAsync(
            int propertyId,
            string documentType,
            string uploadedBy,
            Stream fileStream,
            string fileName,
            string contentType)
        {
            var property = await _propertyRepository.GetByIdAsync(propertyId);
            if (property == null)
                throw new NotFoundException("La propiedad no existe");

            if (property.AgentId != uploadedBy)
                throw new ValidationException("Solo puedes agregar documentos a tus propias propiedades.");

            if (!DocumentTypeConstants.IsValid(documentType))
                throw new ValidationException("Tipo de documento inválido.");

            await _fileValidationService.ValidateAsync(fileStream, fileName, contentType, FileUploadPolicy.LegalDocument);

            var fileUrl = await _fileStorageService.UploadFileAsync(fileStream, fileName, ContainerName);

            var document = new PropertyDocument
            {
                PropertyId = propertyId,
                DocumentType = documentType,
                FileUrl = fileUrl,
                OriginalFileName = fileName,
                ContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType,
                SizeBytes = fileStream.Length,
                UploadedBy = uploadedBy
            };

            await _documentRepository.AddAsync(document);
            document.Property ??= property;

            // Batch lookup para el documento recién subido (solo 1 usuario)
            var userDict = await _accountService.GetUsersByIdsAsync(new[] { uploadedBy });
            var vm = MapToViewModel(document, userDict);
            vm.FileUrl = await ResolvePresignedUrlAsync(vm.FileUrl);
            return vm;
        }

        public async Task<string> GetDownloadUrlAsync(int documentId, string currentUserId, bool isAdmin)
        {
            var document = await _documentRepository.GetByIdAsync(documentId);
            if (document == null)
                throw new NotFoundException("El documento no existe");

            if (!isAdmin && document.UploadedBy != currentUserId)
            {
                var property = document.Property ?? await _propertyRepository.GetByIdAsync(document.PropertyId);
                if (property == null || property.AgentId != currentUserId)
                    throw new ValidationException("No tiene permisos para descargar este documento.");
            }

            return await ResolvePresignedUrlAsync(document.FileUrl);
        }

        public async Task<List<PropertyDocumentViewModel>> GetByPropertyIdAsync(int propertyId, string currentUserId, bool isAdmin)
        {
            var property = await _propertyRepository.GetByIdAsync(propertyId);
            if (property == null)
                throw new NotFoundException("La propiedad no existe");

            if (!isAdmin && property.AgentId != currentUserId)
                throw new ValidationException("No tiene permisos para ver estos documentos.");

            var documents = await _documentRepository.GetByPropertyIdAsync(propertyId);
            return await MapListWithBatchLookupAsync(documents);
        }

        public async Task<List<PropertyDocumentViewModel>> GetAllAsync()
        {
            var documents = await _documentRepository.GetAllAsync();
            return await MapListWithBatchLookupAsync(documents);
        }

        public async Task DeleteAsync(int documentId, string currentUserId, bool isAdmin)
        {
            var document = await _documentRepository.GetByIdAsync(documentId);
            if (document == null)
                throw new NotFoundException("El documento no existe");

            if (!isAdmin && document.UploadedBy != currentUserId)
            {
                var property = await _propertyRepository.GetByIdAsync(document.PropertyId);
                if (property == null || property.AgentId != currentUserId)
                    throw new ValidationException("No tiene permisos para eliminar este documento.");
            }

            await _documentRepository.DeleteAsync(document);

            if (!string.IsNullOrEmpty(document.FileUrl))
            {
                try
                {
                    await _fileStorageService.DeleteFileAsync(document.FileUrl, ContainerName);
                }
                catch
                {
                    // El archivo físico no se encuentra: se ignora, el registro ya se eliminó.
                }
            }
        }

        // ── Helpers ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Batch lookup: 1 sola query para todos los uploaders — elimina el N+1 en listados.
        /// </summary>
        private async Task<List<PropertyDocumentViewModel>> MapListWithBatchLookupAsync(
            List<PropertyDocument> documents)
        {
            var uploaderIds = documents
                .Select(d => d.UploadedBy)
                .Where(id => !string.IsNullOrEmpty(id))
                .Distinct();

            var userDict = await _accountService.GetUsersByIdsAsync(uploaderIds);

            var result = new List<PropertyDocumentViewModel>(documents.Count);
            foreach (var doc in documents)
            {
                var vm = MapToViewModel(doc, userDict);
                vm.FileUrl = await ResolvePresignedUrlAsync(vm.FileUrl);
                result.Add(vm);
            }

            return result;
        }

        private async Task<string> ResolvePresignedUrlAsync(string storedKeyOrUrl)
        {
            if (string.IsNullOrWhiteSpace(storedKeyOrUrl))
            {
                return storedKeyOrUrl;
            }

            var resolved = await _fileStorageService.GetPresignedReadUrlAsync(storedKeyOrUrl, TimeSpan.FromMinutes(15));
            return string.IsNullOrWhiteSpace(resolved) ? storedKeyOrUrl : resolved;
        }

        private static PropertyDocumentViewModel MapToViewModel(
            PropertyDocument d,
            Dictionary<string, RealEstateApp.Core.Application.DTOs.Account.AccountUserDto> userDict)
        {
            var vm = new PropertyDocumentViewModel
            {
                Id = d.Id,
                PublicId = d.PublicId,
                PropertyId = d.PropertyId,
                PropertyPublicId = d.Property?.PublicId ?? Guid.Empty,
                PropertyCode = d.Property?.Code,
                PropertyName = d.Property?.Name,
                DocumentType = d.DocumentType,
                FileUrl = d.FileUrl,
                OriginalFileName = d.OriginalFileName,
                ContentType = d.ContentType,
                SizeBytes = d.SizeBytes,
                UploadedBy = d.UploadedBy,
                UploadedAt = d.Created
            };

            if (userDict.TryGetValue(d.UploadedBy, out var uploader))
            {
                vm.UploadedByName = !string.IsNullOrEmpty(uploader.UserName)
                    ? uploader.UserName
                    : uploader.Email;
            }

            return vm;
        }
    }
}