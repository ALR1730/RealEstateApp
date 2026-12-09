using System.Collections.Generic;
using System.Threading.Tasks;
using RealEstateApp.Core.Application.DTOs.PropertyType;

namespace RealEstateApp.Core.Application.Interfaces.Services
{
    /// <summary>
    /// Servicio de aplicación para CRUD de tipos de propiedad.
    /// </summary>
    public interface IPropertyTypeService
    {
        Task<List<PropertyTypeResponse>> GetAllViewModel();
        Task<SavePropertyTypeRequest?> GetByIdSaveViewModel(int id);
        Task<SavePropertyTypeRequest> Add(SavePropertyTypeRequest vm);
        Task Update(SavePropertyTypeRequest vm, int id);
        Task Delete(int id);
    }
}
