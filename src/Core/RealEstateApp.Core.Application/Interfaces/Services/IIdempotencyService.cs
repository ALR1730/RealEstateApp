using System;
using System.Threading.Tasks;
using RealEstateApp.Core.Application.DTOs.Payment;

namespace RealEstateApp.Core.Application.Interfaces.Services
{
    public interface IIdempotencyService
    {
        Task<IdempotencyLookupResult> TryGetAsync(string key, string userId, string route, string requestHash);
        Task SaveAsync(string key, string userId, string route, string requestHash, int statusCode, string responsePayload, TimeSpan? ttl = null);
        string ComputeRequestHash(string payload);
    }
}
