using System.Collections.Generic;
using System.Threading.Tasks;
using RealEstateApp.Core.Application.DTOs.Common;
using RealEstateApp.Core.Application.DTOs.Dashboard;
using RealEstateApp.Core.Application.DTOs.Property;

namespace RealEstateApp.Core.Application.Interfaces.Services
{
    /// <summary>
    /// Servicio de aplicación para gestión de propiedades.
    /// CRUD, filtros combinados, gestión de imágenes y cambio de estado.
    /// </summary>
    public interface IPropertyService
    {
        Task<List<PropertyResponse>> GetAllViewModel();
        Task<PagedResult<PropertyResponse>> GetAllPagedAsync(
            int page = PagedResult<PropertyResponse>.DefaultPage,
            int pageSize = PagedResult<PropertyResponse>.DefaultPageSize);
        Task<PropertyResponse?> GetByIdViewModel(int id);
        Task<SavePropertyRequest?> GetByIdSaveViewModel(int id);
        Task<SavePropertyRequest> Add(SavePropertyRequest vm);
        Task<SavePropertyRequest> AddForOwnerAsync(SavePropertyRequest vm, string ownerUserId);
        Task<OwnerPropertiesSummaryDto> GetOwnerPropertiesSummaryAsync(string ownerUserId);
        Task Update(SavePropertyRequest vm, int id);
        Task Delete(int id);
        Task DeleteImage(int imageId);

        /// <summary>
        /// Filtra propiedades por criterios combinados.
        /// </summary>
        Task<List<PropertyResponse>> GetAllWithFilters(PropertyFilterRequest filters);

        /// <summary>
        /// Filtra propiedades por criterios combinados devolviendo una página acotada.
        /// </summary>
        Task<PagedResult<PropertyResponse>> GetWithFiltersPagedAsync(PropertyFilterRequest filters, bool includeSold = true);

        /// <summary>
        /// Obtiene propiedades de un agente específico.
        /// </summary>
        Task<List<PropertyResponse>> GetByAgentId(string agentId);

        /// <summary>
        /// Busca una propiedad por su código único de 6 dígitos.
        /// </summary>
        Task<PropertyResponse?> GetByCode(string code);

        /// <summary>
        /// Reasigna una propiedad a un nuevo agente.
        /// </summary>
        Task ReassignAgent(int propertyId, string newAgentId);

        /// <summary>
        /// Alterna el estado de propiedad destacada (Featured) por una cantidad de días.
        /// </summary>
        Task ToggleFeaturedAsync(int propertyId, int durationDays = 30);

        /// <summary>
        /// Obtiene la lista de sectores únicos registrados en las propiedades de la base de datos.
        /// </summary>
        Task<List<string>> GetDistinctSectorsAsync(int? provinceId = null, int? municipalityId = null);

        /// <summary>
        /// Obtiene el historial de precios y análisis de tendencias de una propiedad.
        /// </summary>
        Task<List<PriceHistoryResponse>> GetPriceHistoryAsync(int propertyId);

        /// <summary>
        /// Obtiene métricas ejecutivas agregadas para el Dashboard sin volcado de entidades a memoria.
        /// </summary>
        Task<PropertyDashboardMetricsDto> GetDashboardMetricsAsync();
    }
}
