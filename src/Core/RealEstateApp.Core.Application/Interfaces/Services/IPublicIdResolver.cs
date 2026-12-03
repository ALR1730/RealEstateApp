using System;
using System.Threading;
using System.Threading.Tasks;
using RealEstateApp.Core.Domain.Common;

namespace RealEstateApp.Core.Application.Interfaces.Services
{
    /// <summary>
    /// Resuelve identificadores públicos opacos (UUIDv7) hacia el identificador entero interno de BD.
    /// </summary>
    public interface IPublicIdResolver
    {
        Task<int?> ResolveIdAsync<TEntity>(Guid publicId, CancellationToken cancellationToken = default)
            where TEntity : AuditableBaseEntity, IHasPublicId;
    }
}
