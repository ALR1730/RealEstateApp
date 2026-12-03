namespace RealEstateApp.Core.Application.Settings
{
    /// <summary>
    /// Configuración de almacenamiento de archivos stateless (Cloudflare R2 / AWS S3 / Local dev).
    /// Mapeado desde la sección "Storage".
    /// </summary>
    public class StorageSettings
    {
        public string Provider { get; set; } = "Local";
        public string Endpoint { get; set; } = string.Empty;
        public string Region { get; set; } = "auto";
        public string PublicBucket { get; set; } = string.Empty;
        public string PrivateBucket { get; set; } = string.Empty;
        public string PublicBaseUrl { get; set; } = string.Empty;
        public string AccessKeyId { get; set; } = string.Empty;
        public string SecretAccessKey { get; set; } = string.Empty;
        public bool AllowLocalFallbackInProduction { get; set; } = false;
        public int PresignedUrlTtlMinutes { get; set; } = 15;
    }
}
