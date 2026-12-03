using System;

namespace RealEstateApp.Core.Domain.Common
{
    /// <summary>
    /// Contrato para entidades expuestas públicamente mediante identificador opaco UUIDv7.
    /// </summary>
    public interface IHasPublicId
    {
        Guid PublicId { get; set; }
    }
}
