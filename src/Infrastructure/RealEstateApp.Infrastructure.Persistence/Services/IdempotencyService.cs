using System;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using RealEstateApp.Core.Application.DTOs.Payment;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Domain.Entities;
using RealEstateApp.Infrastructure.Persistence.Contexts;

namespace RealEstateApp.Infrastructure.Persistence.Services
{
    public class IdempotencyService : IIdempotencyService
    {
        private static readonly TimeSpan DefaultTtl = TimeSpan.FromHours(24);
        private readonly ApplicationDbContext _dbContext;

        public IdempotencyService(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        }

        public string ComputeRequestHash(string payload)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload ?? string.Empty));
            return Convert.ToHexStringLower(bytes);
        }

        public async Task<IdempotencyLookupResult> TryGetAsync(string key, string userId, string route, string requestHash)
        {
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(route))
            {
                return new IdempotencyLookupResult { Found = false };
            }

            var existing = await _dbContext.IdempotencyRecords
                .FirstOrDefaultAsync(r => r.Key == key && r.UserId == userId && r.Route == route);

            if (existing == null)
            {
                return new IdempotencyLookupResult { Found = false };
            }

            if (existing.IsExpired(DateTime.UtcNow))
            {
                _dbContext.IdempotencyRecords.Remove(existing);
                await _dbContext.SaveChangesAsync();
                return new IdempotencyLookupResult { Found = false };
            }

            if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
            {
                return new IdempotencyLookupResult
                {
                    Found = true,
                    HasPayloadConflict = true,
                    StatusCode = existing.StatusCode,
                    ResponsePayload = existing.ResponsePayload
                };
            }

            return new IdempotencyLookupResult
            {
                Found = true,
                HasPayloadConflict = false,
                StatusCode = existing.StatusCode,
                ResponsePayload = existing.ResponsePayload
            };
        }

        public async Task SaveAsync(
            string key,
            string userId,
            string route,
            string requestHash,
            int statusCode,
            string responsePayload,
            TimeSpan? ttl = null)
        {
            var utcNow = DateTime.UtcNow;
            var effectiveTtl = ttl.HasValue && ttl.Value > TimeSpan.Zero ? ttl.Value : DefaultTtl;

            var record = new IdempotencyRecord
            {
                Key = key,
                UserId = userId,
                Route = route,
                RequestHash = requestHash,
                StatusCode = statusCode,
                ResponsePayload = responsePayload ?? string.Empty,
                CreatedAt = utcNow,
                ExpiresAt = utcNow.Add(effectiveTtl)
            };

            try
            {
                _dbContext.IdempotencyRecords.Add(record);
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                _dbContext.Entry(record).State = EntityState.Detached;
            }
        }
    }
}
