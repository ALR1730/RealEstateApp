using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.Settings;
using RealEstateApp.Core.Domain.Exceptions;

namespace RealEstateApp.Infrastructure.Shared.Services
{
    /// <summary>
    /// Almacenamiento de archivos stateless compatible con Cloudflare R2 y AWS S3 usando firma AWS SigV4 nativa.
    /// Los documentos privados y archivos KYC se guardan en bucket privado y solo se exponen vía presigned URLs (TTL <= 15 min).
    /// </summary>
    public class CloudFileStorageService : IFileStorageService
    {
        public const int MaxPresignedTtlSeconds = 900;
        public const string PrivateKeyScheme = "private://";

        private const string Algorithm = "AWS4-HMAC-SHA256";
        private const string ServiceName = "s3";
        private const string TerminationString = "aws4_request";
        private static readonly Regex SafeContainerRegex = new("^[a-zA-Z0-9_-]+$", RegexOptions.Compiled);

        private readonly StorageSettings _settings;
        private readonly Uri _endpointUri;
        private readonly string _region;
        private readonly IHttpClientFactory? _httpClientFactory;
        private readonly ILogger<CloudFileStorageService> _logger;

        public CloudFileStorageService(
            StorageSettings settings,
            IHttpClientFactory? httpClientFactory = null,
            ILogger<CloudFileStorageService>? logger = null)
        {
            _settings = settings ?? throw new InvalidOperationException("La configuración de almacenamiento cloud es requerida.");

            if (string.IsNullOrWhiteSpace(_settings.Endpoint) ||
                !Uri.TryCreate(_settings.Endpoint.Trim().TrimEnd('/'), UriKind.Absolute, out var endpointUri))
            {
                throw new InvalidOperationException("El Endpoint de almacenamiento S3/R2 es obligatorio y debe ser una URL válida.");
            }

            if (string.IsNullOrWhiteSpace(_settings.AccessKeyId) ||
                string.IsNullOrWhiteSpace(_settings.SecretAccessKey))
            {
                throw new InvalidOperationException("Las credenciales AccessKeyId y SecretAccessKey de S3/R2 son obligatorias.");
            }

            if (string.IsNullOrWhiteSpace(_settings.PublicBucket) &&
                string.IsNullOrWhiteSpace(_settings.PrivateBucket))
            {
                throw new InvalidOperationException("Debe configurar al menos un bucket (PublicBucket o PrivateBucket) para S3/R2.");
            }

            _endpointUri = endpointUri;
            _region = string.IsNullOrWhiteSpace(_settings.Region) ? "auto" : _settings.Region.Trim();
            _httpClientFactory = httpClientFactory;
            _logger = logger ?? NullLogger<CloudFileStorageService>.Instance;
        }

        public static bool IsPrivateContainer(string containerName)
        {
            if (string.IsNullOrWhiteSpace(containerName)) return false;

            var normalized = containerName.Trim();
            return string.Equals(normalized, "property-documents", StringComparison.OrdinalIgnoreCase)
                   || string.Equals(normalized, "verifications", StringComparison.OrdinalIgnoreCase);
        }

        public async Task<string> UploadFileAsync(Stream fileStream, string fileName, string containerName)
        {
            ValidateContainerName(containerName);
            ArgumentNullException.ThrowIfNull(fileStream);

            var normalizedContainer = containerName.Trim();
            var isPrivate = IsPrivateContainer(normalizedContainer);
            var bucket = ResolveBucketForContainer(normalizedContainer);
            var extension = Path.GetExtension(fileName ?? string.Empty);
            var objectKey = $"{normalizedContainer}/{Guid.NewGuid():N}{extension}";

            var payloadBytes = await ReadStreamBytesAsync(fileStream);
            var payloadHashHex = ComputeSha256Hex(payloadBytes);
            var utcNow = DateTime.UtcNow;

            var targetUri = BuildObjectUri(bucket, objectKey);
            using var request = new HttpRequestMessage(HttpMethod.Put, targetUri)
            {
                Content = new ByteArrayContent(payloadBytes)
            };

            SignRequestHeaders(request, targetUri, "PUT", payloadHashHex, utcNow);

            using var client = _httpClientFactory?.CreateClient() ?? new HttpClient();
            using var response = await client.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Error al subir objeto a almacenamiento S3/R2. StatusCode: {StatusCode}, Bucket: {Bucket}, Key: {ObjectKey}",
                    (int)response.StatusCode,
                    bucket,
                    objectKey);
                throw new InvalidOperationException($"Error al subir el archivo al almacenamiento cloud ({(int)response.StatusCode}).");
            }

            if (isPrivate)
            {
                return $"{PrivateKeyScheme}{bucket}/{objectKey}";
            }

            if (!string.IsNullOrWhiteSpace(_settings.PublicBaseUrl))
            {
                return $"{_settings.PublicBaseUrl.Trim().TrimEnd('/')}/{objectKey}";
            }

            return $"{_endpointUri.ToString().TrimEnd('/')}/{bucket}/{objectKey}";
        }

        public async Task DeleteFileAsync(string fileUrl, string containerName)
        {
            ValidateContainerName(containerName);
            EnsureSafePathInput(fileUrl);

            var (bucket, objectKey) = ResolveBucketAndKey(fileUrl, containerName.Trim());
            var targetUri = BuildObjectUri(bucket, objectKey);
            var payloadHashHex = ComputeSha256Hex(Array.Empty<byte>());
            var utcNow = DateTime.UtcNow;

            using var request = new HttpRequestMessage(HttpMethod.Delete, targetUri);
            SignRequestHeaders(request, targetUri, "DELETE", payloadHashHex, utcNow);

            using var client = _httpClientFactory?.CreateClient() ?? new HttpClient();
            using var response = await client.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "No se pudo eliminar objeto en S3/R2. StatusCode: {StatusCode}, Bucket: {Bucket}, Key: {ObjectKey}",
                    (int)response.StatusCode,
                    bucket,
                    objectKey);
            }
        }

        public Task<string> GetPresignedReadUrlAsync(string fileKeyOrUrl, TimeSpan? ttl = null)
        {
            var signedUrl = GeneratePresignedReadUrl(fileKeyOrUrl, ttl, DateTime.UtcNow);
            return Task.FromResult(signedUrl);
        }

        public string GeneratePresignedReadUrl(string fileKeyOrUrl, TimeSpan? ttl, DateTime utcNow)
        {
            EnsureSafePathInput(fileKeyOrUrl);

            var expiresSeconds = ResolvePresignedTtlSeconds(ttl);
            var (bucket, objectKey) = ResolveBucketAndKey(fileKeyOrUrl, fallbackContainer: null);

            var utc = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
            var amzDate = utc.ToString("yyyyMMddTHHmmssZ", CultureInfo.InvariantCulture);
            var dateStamp = utc.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            var credentialScope = $"{dateStamp}/{_region}/{ServiceName}/{TerminationString}";
            var credential = $"{_settings.AccessKeyId.Trim()}/{credentialScope}";

            var objectUri = BuildObjectUri(bucket, objectKey);
            var canonicalUri = EncodeCanonicalUri(objectUri.AbsolutePath);
            var hostHeader = objectUri.IsDefaultPort ? objectUri.Host : $"{objectUri.Host}:{objectUri.Port}";

            var queryParams = new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["X-Amz-Algorithm"] = Algorithm,
                ["X-Amz-Credential"] = credential,
                ["X-Amz-Date"] = amzDate,
                ["X-Amz-Expires"] = expiresSeconds.ToString(CultureInfo.InvariantCulture),
                ["X-Amz-SignedHeaders"] = "host"
            };

            var canonicalQuery = string.Join(
                "&",
                queryParams.Select(kvp => $"{AwsUrlEncode(kvp.Key)}={AwsUrlEncode(kvp.Value)}"));

            var canonicalHeaders = $"host:{hostHeader}\n";
            var canonicalRequest = $"GET\n{canonicalUri}\n{canonicalQuery}\n{canonicalHeaders}\nhost\nUNSIGNED-PAYLOAD";

            var canonicalRequestHash = ComputeSha256Hex(Encoding.UTF8.GetBytes(canonicalRequest));
            var stringToSign = $"{Algorithm}\n{amzDate}\n{credentialScope}\n{canonicalRequestHash}";

            var signingKey = DeriveSigningKey(_settings.SecretAccessKey.Trim(), dateStamp, _region, ServiceName);
            var signatureHex = Convert.ToHexStringLower(ComputeHmacSha256(signingKey, stringToSign));

            var baseUriText = objectUri.GetLeftPart(UriPartial.Path);
            return $"{baseUriText}?{canonicalQuery}&X-Amz-Signature={signatureHex}";
        }

        private int ResolvePresignedTtlSeconds(TimeSpan? ttl)
        {
            if (ttl.HasValue)
            {
                if (ttl.Value <= TimeSpan.Zero || ttl.Value.TotalSeconds > MaxPresignedTtlSeconds)
                {
                    throw new ValidationException($"El TTL de la presigned URL debe ser mayor a 0 y menor o igual a {MaxPresignedTtlSeconds} segundos.");
                }

                return Math.Max(1, (int)Math.Round(ttl.Value.TotalSeconds));
            }

            var defaultSeconds = (_settings.PresignedUrlTtlMinutes > 0 ? _settings.PresignedUrlTtlMinutes : 15) * 60;
            return Math.Clamp(defaultSeconds, 1, MaxPresignedTtlSeconds);
        }

        private string ResolveBucketForContainer(string containerName)
        {
            if (IsPrivateContainer(containerName))
            {
                return !string.IsNullOrWhiteSpace(_settings.PrivateBucket)
                    ? _settings.PrivateBucket.Trim()
                    : _settings.PublicBucket.Trim();
            }

            return !string.IsNullOrWhiteSpace(_settings.PublicBucket)
                ? _settings.PublicBucket.Trim()
                : _settings.PrivateBucket.Trim();
        }

        private (string Bucket, string ObjectKey) ResolveBucketAndKey(string fileKeyOrUrl, string? fallbackContainer)
        {
            var trimmed = fileKeyOrUrl.Trim();

            if (trimmed.StartsWith(PrivateKeyScheme, StringComparison.OrdinalIgnoreCase))
            {
                var remainder = trimmed[PrivateKeyScheme.Length..].TrimStart('/');
                var slashIdx = remainder.IndexOf('/');
                if (slashIdx <= 0 || slashIdx == remainder.Length - 1)
                {
                    throw new ValidationException("Clave privada de almacenamiento inválida.");
                }

                return (remainder[..slashIdx], remainder[(slashIdx + 1)..]);
            }

            if (Uri.TryCreate(trimmed, UriKind.Absolute, out var absoluteUri) &&
                (absoluteUri.Scheme == Uri.UriSchemeHttp || absoluteUri.Scheme == Uri.UriSchemeHttps))
            {
                var path = absoluteUri.AbsolutePath.Trim('/');
                if (!string.IsNullOrWhiteSpace(_settings.PublicBaseUrl) &&
                    trimmed.StartsWith(_settings.PublicBaseUrl.Trim().TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
                {
                    var pubBasePath = new Uri(_settings.PublicBaseUrl.Trim().TrimEnd('/')).AbsolutePath.Trim('/');
                    var relKey = string.IsNullOrEmpty(pubBasePath)
                        ? path
                        : path[pubBasePath.Length..].TrimStart('/');
                    return (ResolveBucketForContainer(fallbackContainer ?? ExtractFirstSegment(relKey)), relKey);
                }

                var segIdx = path.IndexOf('/');
                if (segIdx > 0 && segIdx < path.Length - 1)
                {
                    return (path[..segIdx], path[(segIdx + 1)..]);
                }

                throw new ValidationException("URL de almacenamiento cloud inválida.");
            }

            var normalizedKey = trimmed.Replace('\\', '/').TrimStart('/');
            if (normalizedKey.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase))
            {
                normalizedKey = normalizedKey["uploads/".Length..];
            }

            var container = fallbackContainer ?? ExtractFirstSegment(normalizedKey);
            return (ResolveBucketForContainer(container), normalizedKey);
        }

        private static string ExtractFirstSegment(string key)
        {
            var idx = key.IndexOf('/');
            return idx > 0 ? key[..idx] : key;
        }

        private Uri BuildObjectUri(string bucket, string objectKey)
        {
            var baseEndpoint = _endpointUri.ToString().TrimEnd('/');
            var encodedSegments = string.Join(
                "/",
                objectKey.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(AwsUrlEncode));
            return new Uri($"{baseEndpoint}/{AwsUrlEncode(bucket)}/{encodedSegments}");
        }

        private void SignRequestHeaders(
            HttpRequestMessage request,
            Uri targetUri,
            string httpMethod,
            string payloadHashHex,
            DateTime utcNow)
        {
            var amzDate = utcNow.ToString("yyyyMMddTHHmmssZ", CultureInfo.InvariantCulture);
            var dateStamp = utcNow.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            var credentialScope = $"{dateStamp}/{_region}/{ServiceName}/{TerminationString}";
            var hostHeader = targetUri.IsDefaultPort ? targetUri.Host : $"{targetUri.Host}:{targetUri.Port}";

            request.Headers.Host = hostHeader;
            request.Headers.TryAddWithoutValidation("x-amz-date", amzDate);
            request.Headers.TryAddWithoutValidation("x-amz-content-sha256", payloadHashHex);

            var canonicalUri = EncodeCanonicalUri(targetUri.AbsolutePath);
            var canonicalHeaders = $"host:{hostHeader}\nx-amz-content-sha256:{payloadHashHex}\nx-amz-date:{amzDate}\n";
            const string signedHeaders = "host;x-amz-content-sha256;x-amz-date";

            var canonicalRequest = $"{httpMethod}\n{canonicalUri}\n\n{canonicalHeaders}\n{signedHeaders}\n{payloadHashHex}";
            var canonicalRequestHash = ComputeSha256Hex(Encoding.UTF8.GetBytes(canonicalRequest));
            var stringToSign = $"{Algorithm}\n{amzDate}\n{credentialScope}\n{canonicalRequestHash}";

            var signingKey = DeriveSigningKey(_settings.SecretAccessKey.Trim(), dateStamp, _region, ServiceName);
            var signatureHex = Convert.ToHexStringLower(ComputeHmacSha256(signingKey, stringToSign));

            var authorizationParameter = $"Credential={_settings.AccessKeyId.Trim()}/{credentialScope}, SignedHeaders={signedHeaders}, Signature={signatureHex}";
            request.Headers.Authorization = new AuthenticationHeaderValue(Algorithm, authorizationParameter);
        }

        private static void ValidateContainerName(string containerName)
        {
            if (string.IsNullOrWhiteSpace(containerName) || !SafeContainerRegex.IsMatch(containerName.Trim()))
            {
                throw new ValidationException("El nombre del contenedor de archivos es inválido.");
            }
        }

        private static void EnsureSafePathInput(string input)
        {
            if (string.IsNullOrWhiteSpace(input) || input.Contains("..", StringComparison.Ordinal))
            {
                throw new ValidationException("La ruta o clave del archivo es inválida.");
            }
        }

        private static async Task<byte[]> ReadStreamBytesAsync(Stream stream)
        {
            if (stream.CanSeek)
            {
                stream.Position = 0;
            }

            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            return ms.ToArray();
        }

        private static byte[] DeriveSigningKey(string secretKey, string dateStamp, string region, string service)
        {
            var kDate = ComputeHmacSha256(Encoding.UTF8.GetBytes($"AWS4{secretKey}"), dateStamp);
            var kRegion = ComputeHmacSha256(kDate, region);
            var kService = ComputeHmacSha256(kRegion, service);
            return ComputeHmacSha256(kService, TerminationString);
        }

        private static byte[] ComputeHmacSha256(byte[] key, string data)
        {
            using var hmac = new HMACSHA256(key);
            return hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        }

        private static string ComputeSha256Hex(byte[] bytes)
        {
            var hash = SHA256.HashData(bytes);
            return Convert.ToHexStringLower(hash);
        }

        private static string EncodeCanonicalUri(string absolutePath)
        {
            if (string.IsNullOrEmpty(absolutePath) || absolutePath == "/")
            {
                return "/";
            }

            var segments = absolutePath.Split('/', StringSplitOptions.None);
            return string.Join("/", segments.Select(s => AwsUrlEncode(Uri.UnescapeDataString(s))));
        }

        private static string AwsUrlEncode(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;

            var sb = new StringBuilder();
            foreach (var b in Encoding.UTF8.GetBytes(value))
            {
                if ((b >= 'a' && b <= 'z') ||
                    (b >= 'A' && b <= 'Z') ||
                    (b >= '0' && b <= '9') ||
                    b == '_' || b == '-' || b == '~' || b == '.')
                {
                    sb.Append((char)b);
                }
                else
                {
                    sb.Append('%').Append(b.ToString("X2", CultureInfo.InvariantCulture));
                }
            }
            return sb.ToString();
        }
    }
}
