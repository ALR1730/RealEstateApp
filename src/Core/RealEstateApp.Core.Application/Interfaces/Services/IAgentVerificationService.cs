using System.Collections.Generic;
using System.Threading.Tasks;
using RealEstateApp.Core.Application.DTOs.Agent;

namespace RealEstateApp.Core.Application.Interfaces.Services
{
    public interface IAgentVerificationService
    {
        Task<AgentVerificationResponse?> GetByAgentIdAsync(string agentId);
        Task<List<AgentVerificationResponse>> GetAllAsync();
        Task<List<AgentVerificationResponse>> GetPendingAsync();
        Task<bool> SubmitVerificationAsync(AgentVerificationResponse vm);
        Task<bool> ReviewVerificationAsync(int id, bool approved, string? rejectionReason, string adminId);
        Task<bool> IsAgentVerifiedAsync(string agentId);
    }
}
