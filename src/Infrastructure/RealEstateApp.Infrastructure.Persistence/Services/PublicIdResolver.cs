using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Domain.Common;
using RealEstateApp.Infrastructure.Persistence.Contexts;

namespace RealEstateApp.Infrastructure.Persistence.Services
{
    public sealed class PublicIdResolver : IPublicIdResolver
    {
        private readonly ApplicationDbContext _dbContext;

        public PublicIdResolver(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<int?> ResolveIdAsync<TEntity>(
            Guid publicId,
            CancellationToken cancellationToken = default)
            where TEntity : AuditableBaseEntity, IHasPublicId
        {
            if (publicId == Guid.Empty)
            {
                return null;
            }

            return await _dbContext.Set<TEntity>()
                .AsNoTracking()
                .Where(e => e.PublicId == publicId)
                .Select(e => (int?)e.Id)
                .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
