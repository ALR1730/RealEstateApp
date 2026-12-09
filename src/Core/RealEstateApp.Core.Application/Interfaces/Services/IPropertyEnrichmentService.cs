using System.Collections.Generic;
using System.Threading.Tasks;
using RealEstateApp.Core.Application.DTOs.Property;

namespace RealEstateApp.Core.Application.Interfaces.Services
{
    /// <summary>
    /// Contrato de servicio especializado en enriquecimiento de modelos de propiedades
    /// con cálculos multimoneda, nombres de agentes y detección de rebajas de precios.
    /// </summary>
    public interface IPropertyEnrichmentService
    {
        Task EnrichPropertiesWithCurrencyAsync(List<PropertyResponse> viewModels);
        Task EnrichAgentNamesAsync(List<PropertyResponse> viewModels);
        Task EnrichPriceDropAsync(PropertyResponse viewModel);
    }
}
