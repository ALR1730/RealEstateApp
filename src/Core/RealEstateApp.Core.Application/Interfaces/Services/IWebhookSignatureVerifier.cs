using System;

namespace RealEstateApp.Core.Application.Interfaces.Services
{
    public interface IWebhookSignatureVerifier
    {
        bool VerifySignature(string provider, string rawPayload, string? signatureHeader, DateTime? utcNow = null);
    }
}
