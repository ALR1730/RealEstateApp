using System.Collections.Generic;
using System.Threading.Tasks;
using RealEstateApp.Core.Application.DTOs.Improvement;

namespace RealEstateApp.Core.Application.Interfaces.Services
{
    /// <summary>
    /// Servicio de aplicación para CRUD de mejoras.
    /// </summary>
    public interface IImprovementService
    {
        Task<List<ImprovementResponse>> GetAllViewModel();
        Task<SaveImprovementRequest?> GetByIdSaveViewModel(int id);
        Task<SaveImprovementRequest> Add(SaveImprovementRequest vm);
        Task Update(SaveImprovementRequest vm, int id);
        Task Delete(int id);
    }
}
