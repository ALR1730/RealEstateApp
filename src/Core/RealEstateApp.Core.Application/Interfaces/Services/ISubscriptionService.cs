using System.Collections.Generic;
using System.Threading.Tasks;
using RealEstateApp.Core.Application.DTOs.Subscription;

namespace RealEstateApp.Core.Application.Interfaces.Services
{
    public interface ISubscriptionService
    {
        Task<List<SubscriptionPlanResponse>> GetAvailablePlansAsync();
        Task<AgentSubscriptionResponse?> GetCurrentSubscriptionByAgentIdAsync(string agentId);
        Task<AgentSubscriptionDashboardResponse> GetAgentDashboardViewModelAsync(string agentId);
        Task<bool> SubscribeAgentAsync(string agentId, int planId);
        Task<bool> CanAgentCreatePropertyAsync(string agentId);
        Task<(bool Allowed, string Message)> CanAgentFeaturePropertyAsync(string agentId, int propertyId = 0);

        /// <summary>
        /// Configura el porcentaje de comisión (0-100) de un plan (administrador).
        /// </summary>
        Task<bool> UpdatePlanCommissionPercentageAsync(int planId, decimal percentage);

        // ==================== Administración de planes (CRUD) ====================
        Task<List<SubscriptionPlanResponse>> GetAllPlansAsync();
        Task<SubscriptionPlanResponse?> GetPlanByIdAsync(int planId);
        Task<SubscriptionPlanResponse?> CreatePlanAsync(SaveSubscriptionPlanRequest model);
        Task<SubscriptionPlanResponse?> UpdatePlanAsync(int planId, SaveSubscriptionPlanRequest model);
        Task<bool> SetPlanActiveAsync(int planId, bool isActive);
        Task<bool> DeletePlanAsync(int planId);
    }
}
