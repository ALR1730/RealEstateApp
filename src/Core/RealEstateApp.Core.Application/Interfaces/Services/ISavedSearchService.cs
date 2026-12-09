using System.Collections.Generic;
using System.Threading.Tasks;
using RealEstateApp.Core.Application.DTOs.SavedSearch;
using RealEstateApp.Core.Domain.Entities;

namespace RealEstateApp.Core.Application.Interfaces.Services
{
    public interface ISavedSearchService
    {
        Task<List<SavedSearchResponse>> GetUserSavedSearchesAsync(string userId);
        Task<SavedSearchResponse?> GetByIdAsync(int id);
        Task<SaveSavedSearchRequest> SaveSearchAsync(SaveSavedSearchRequest vm);
        Task<bool> ToggleEmailAlertsAsync(int id, string userId);
        Task<bool> DeleteAsync(int id, string userId);
        Task CheckAndNotifyMatchesAsync(Property newProperty);
    }
}
