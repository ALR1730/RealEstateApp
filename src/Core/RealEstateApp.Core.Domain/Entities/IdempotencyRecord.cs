using System;

namespace RealEstateApp.Core.Domain.Entities
{
    /// <summary>
    /// Registro de clave de idempotencia para garantizar ejecución única en cobros y webhooks.
    /// </summary>
    public class IdempotencyRecord
    {
        public int Id { get; set; }
        public string Key { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string Route { get; set; } = string.Empty;
        public string RequestHash { get; set; } = string.Empty;
        public int StatusCode { get; set; }
        public string ResponsePayload { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime ExpiresAt { get; set; }

        public bool IsExpired(DateTime utcNow) => utcNow >= ExpiresAt;
    }
}
