using System.Collections.Generic;
using System.Threading.Tasks;
using RealEstateApp.Core.Application.DTOs.SaleType;

namespace RealEstateApp.Core.Application.Interfaces.Services
{
    /// <summary>
    /// Servicio de aplicación para CRUD de tipos de venta.
    /// </summary>
    public interface ISaleTypeService
    {
        Task<List<SaleTypeResponse>> GetAllViewModel();
        Task<SaveSaleTypeRequest?> GetByIdSaveViewModel(int id);
        Task<SaveSaleTypeRequest> Add(SaveSaleTypeRequest vm);
        Task Update(SaveSaleTypeRequest vm, int id);
        Task Delete(int id);
    }
}
