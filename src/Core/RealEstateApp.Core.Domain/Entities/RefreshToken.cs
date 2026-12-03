using System;

namespace RealEstateApp.Core.Domain.Entities
{
    /// <summary>
    /// Representa un refresh token persistido de forma segura (únicamente su hash SHA-256)
    /// para rotación opaca y detección de reutilización por familia de sesión.
    /// </summary>
    public class RefreshToken
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string TokenHash { get; set; } = string.Empty;
        public string FamilyId { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime ExpiresAt { get; set; }
        public DateTime? RevokedAt { get; set; }
        public string? ReplacedByTokenHash { get; set; }

        public bool IsRevoked => RevokedAt.HasValue;

        public bool IsExpired(DateTime utcNow) => utcNow >= ExpiresAt;

        public bool IsActive(DateTime utcNow) => !IsRevoked && !IsExpired(utcNow);

        public void Revoke(DateTime utcNow, string? replacedByTokenHash = null)
        {
            if (!RevokedAt.HasValue)
            {
                RevokedAt = utcNow;
            }

            if (!string.IsNullOrWhiteSpace(replacedByTokenHash))
            {
                ReplacedByTokenHash = replacedByTokenHash;
            }
        }
    }
}
