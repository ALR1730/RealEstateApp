using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using RealEstateApp.Core.Application.Interfaces.Services;

namespace RealEstateApp.Infrastructure.Shared.Services
{
    public class WebhookSignatureVerifier : IWebhookSignatureVerifier
    {
        private const int DefaultToleranceSeconds = 300;
        private readonly IConfiguration? _configuration;

        public WebhookSignatureVerifier(IConfiguration? configuration = null)
        {
            _configuration = configuration;
        }

        public bool VerifySignature(string provider, string rawPayload, string? signatureHeader, DateTime? utcNow = null)
        {
            if (string.IsNullOrWhiteSpace(provider) || string.IsNullOrWhiteSpace(signatureHeader) || rawPayload == null)
            {
                return false;
            }

            if (string.Equals(provider.Trim(), "stripe", StringComparison.OrdinalIgnoreCase))
            {
                return VerifyStripeSignature(rawPayload, signatureHeader, utcNow ?? DateTime.UtcNow);
            }

            if (string.Equals(provider.Trim(), "generic", StringComparison.OrdinalIgnoreCase))
            {
                return VerifyGenericSignature(rawPayload, signatureHeader);
            }

            return false;
        }

        private bool VerifyStripeSignature(string rawPayload, string signatureHeader, DateTime utcNow)
        {
            var secret = ResolveSecret("Payments:StripeWebhookSecret", "STRIPE_WEBHOOK_SECRET");
            if (string.IsNullOrWhiteSpace(secret))
            {
                return false;
            }

            long? timestamp = null;
            var signaturesV1 = new List<string>();

            foreach (var part in signatureHeader.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var idx = part.IndexOf('=');
                if (idx <= 0 || idx == part.Length - 1) continue;

                var key = part[..idx].Trim();
                var value = part[(idx + 1)..].Trim();

                if (string.Equals(key, "t", StringComparison.Ordinal) &&
                    long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedTs))
                {
                    timestamp = parsedTs;
                }
                else if (string.Equals(key, "v1", StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(value))
                {
                    signaturesV1.Add(value);
                }
            }

            if (!timestamp.HasValue || signaturesV1.Count == 0)
            {
                return false;
            }

            var toleranceSeconds = ResolveToleranceSeconds();
            var nowUnix = new DateTimeOffset(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc)).ToUnixTimeSeconds();
            if (Math.Abs(nowUnix - timestamp.Value) > toleranceSeconds)
            {
                return false;
            }

            var signedPayload = $"{timestamp.Value}.{rawPayload}";
            var expectedBytes = ComputeHmacSha256(secret, signedPayload);

            foreach (var candidateHex in signaturesV1)
            {
                if (TryHexEqualsConstantTime(candidateHex, expectedBytes))
                {
                    return true;
                }
            }

            return false;
        }

        private bool VerifyGenericSignature(string rawPayload, string signatureHeader)
        {
            var secret = ResolveSecret("Payments:GenericWebhookSecret", "WEBHOOK_SECRET");
            if (string.IsNullOrWhiteSpace(secret))
            {
                return false;
            }

            var normalized = signatureHeader.Trim();
            if (normalized.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized["sha256=".Length..].Trim();
            }

            var expectedBytes = ComputeHmacSha256(secret, rawPayload);
            return TryHexEqualsConstantTime(normalized, expectedBytes);
        }

        private string? ResolveSecret(string configKey, string envVarName)
        {
            var configured = _configuration?[configKey];
            if (!string.IsNullOrWhiteSpace(configured))
            {
                return configured.Trim();
            }

            var configuredEnvKey = _configuration?[envVarName];
            if (!string.IsNullOrWhiteSpace(configuredEnvKey))
            {
                return configuredEnvKey.Trim();
            }

            var fromEnv = Environment.GetEnvironmentVariable(envVarName);
            return string.IsNullOrWhiteSpace(fromEnv) ? null : fromEnv.Trim();
        }

        private int ResolveToleranceSeconds()
        {
            var configured = _configuration?["Payments:WebhookToleranceSeconds"];
            if (int.TryParse(configured, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) && parsed > 0)
            {
                return parsed;
            }

            return DefaultToleranceSeconds;
        }

        private static byte[] ComputeHmacSha256(string secret, string payload)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            return hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
        }

        private static bool TryHexEqualsConstantTime(string candidateHex, byte[] expectedBytes)
        {
            try
            {
                var candidateBytes = Convert.FromHexString(candidateHex);
                return candidateBytes.Length == expectedBytes.Length
                       && CryptographicOperations.FixedTimeEquals(candidateBytes, expectedBytes);
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
