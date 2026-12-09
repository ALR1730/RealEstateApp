using System.Collections.Generic;
using RealEstateApp.Core.Domain.Entities;
using ImprovementVM = RealEstateApp.Core.Application.DTOs.Improvement.ImprovementResponse;
using PropertyTypeVM = RealEstateApp.Core.Application.DTOs.PropertyType.PropertyTypeResponse;
using SaleTypeVM = RealEstateApp.Core.Application.DTOs.SaleType.SaleTypeResponse;

namespace RealEstateApp.Core.Application.Services.AiSearch
{
    public sealed class AiSearchCatalogSnapshot
    {
        public AiSearchCatalogSnapshot(
            IReadOnlyList<PropertyTypeVM> propertyTypes,
            IReadOnlyList<SaleTypeVM> saleTypes,
            IReadOnlyList<ImprovementVM> improvements,
            IReadOnlyList<Province> provinces)
        {
            PropertyTypes = propertyTypes;
            SaleTypes = saleTypes;
            Improvements = improvements;
            Provinces = provinces;
        }

        public IReadOnlyList<PropertyTypeVM> PropertyTypes { get; }
        public IReadOnlyList<SaleTypeVM> SaleTypes { get; }
        public IReadOnlyList<ImprovementVM> Improvements { get; }
        public IReadOnlyList<Province> Provinces { get; }
    }
}
