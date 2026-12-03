using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace RealEstateApp.Core.Application.DTOs.Account
{
    public class AuthenticationResponse
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new();
        public bool IsVerified { get; set; }
        public bool HasError { get; set; }
        public string? Error { get; set; }

        public string? JWToken { get; set; }

        [JsonIgnore]
        public string? RefreshToken { get; set; }

        [JsonIgnore]
        public DateTime? RefreshTokenExpiresAt { get; set; }

        [JsonIgnore]
        public bool RefreshTokenReuseDetected { get; set; }
    }
}
