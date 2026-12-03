using System;
using System.Globalization;
using System.Net.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.Settings;
using RealEstateApp.Infrastructure.Shared.Services;

namespace RealEstateApp.Infrastructure.Shared
{
    public static class ServiceRegistration
    {
        public static void AddSharedInfrastructure(this IServiceCollection services, string webRootPath = "wwwroot")
        {
            services.AddHttpClient();
            services.AddTransient<IEmailService, EmailService>();
            services.AddTransient<IFileStorageService>(provider =>
                ResolveFileStorageService(
                    provider.GetService<IConfiguration>(),
                    webRootPath,
                    provider.GetService<IHttpClientFactory>(),
                    provider.GetService<ILoggerFactory>()));
            services.AddTransient<IFinancingService, FinancingService>();
            services.AddTransient<IPaymentService, PaymentService>();
            services.AddSingleton<IWebhookSignatureVerifier, WebhookSignatureVerifier>();
            services.AddSingleton<IWhatsAppService, WhatsAppService>();
        }

        public static IFileStorageService ResolveFileStorageService(
            IConfiguration? configuration,
            string webRootPath = "wwwroot",
            IHttpClientFactory? httpClientFactory = null,
            ILoggerFactory? loggerFactory = null)
        {
            var settings = BuildStorageSettings(configuration);

            var hasCloudConfig = !string.IsNullOrWhiteSpace(settings.Endpoint)
                                 && !string.IsNullOrWhiteSpace(settings.AccessKeyId)
                                 && !string.IsNullOrWhiteSpace(settings.SecretAccessKey)
                                 && (!string.IsNullOrWhiteSpace(settings.PublicBucket)
                                     || !string.IsNullOrWhiteSpace(settings.PrivateBucket));

            if (hasCloudConfig)
            {
                return new CloudFileStorageService(
                    settings,
                    httpClientFactory,
                    loggerFactory?.CreateLogger<CloudFileStorageService>());
            }

            if (IsNonProductionEnvironment(configuration))
            {
                return new FileStorageService(webRootPath);
            }

            if (settings.AllowLocalFallbackInProduction)
            {
                var logger = loggerFactory?.CreateLogger("StorageResolver");
                logger?.LogWarning(
                    "Almacenamiento local activo explícitamente en producción porque no hay credenciales S3/R2 configuradas.");
                return new FileStorageService(webRootPath);
            }

            throw new InvalidOperationException(
                "Almacenamiento cloud stateless (S3/R2) no configurado para entorno de producción. Configure 'Storage:Endpoint', credenciales y buckets o habilite explícitamente 'Storage:AllowLocalFallbackInProduction=true'.");
        }

        private static StorageSettings BuildStorageSettings(IConfiguration? configuration)
        {
            var ttlRaw = ResolveSetting(configuration, "Storage:PresignedUrlTtlMinutes", "STORAGE_PRESIGNED_TTL_MINUTES");
            var ttlMinutes = int.TryParse(ttlRaw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedTtl) && parsedTtl > 0
                ? parsedTtl
                : 15;

            var fallbackRaw = ResolveSetting(configuration, "Storage:AllowLocalFallbackInProduction", "ALLOW_LOCAL_STORAGE_FALLBACK");
            var allowFallback = bool.TryParse(fallbackRaw, out var parsedFallback) && parsedFallback;

            return new StorageSettings
            {
                Provider = ResolveSetting(configuration, "Storage:Provider", "STORAGE_PROVIDER") ?? "Local",
                Endpoint = ResolveSetting(configuration, "Storage:Endpoint", "STORAGE_ENDPOINT", "R2_ENDPOINT") ?? string.Empty,
                Region = ResolveSetting(configuration, "Storage:Region", "STORAGE_REGION", "R2_REGION") ?? "auto",
                PublicBucket = ResolveSetting(configuration, "Storage:PublicBucket", "STORAGE_PUBLIC_BUCKET", "R2_PUBLIC_BUCKET") ?? string.Empty,
                PrivateBucket = ResolveSetting(configuration, "Storage:PrivateBucket", "STORAGE_PRIVATE_BUCKET", "R2_PRIVATE_BUCKET") ?? string.Empty,
                PublicBaseUrl = ResolveSetting(configuration, "Storage:PublicBaseUrl", "STORAGE_PUBLIC_BASE_URL", "R2_PUBLIC_BASE_URL") ?? string.Empty,
                AccessKeyId = ResolveSetting(configuration, "Storage:AccessKeyId", "STORAGE_ACCESS_KEY_ID", "R2_ACCESS_KEY_ID") ?? string.Empty,
                SecretAccessKey = ResolveSetting(configuration, "Storage:SecretAccessKey", "STORAGE_SECRET_ACCESS_KEY", "R2_SECRET_ACCESS_KEY") ?? string.Empty,
                AllowLocalFallbackInProduction = allowFallback,
                PresignedUrlTtlMinutes = ttlMinutes
            };
        }

        private static string? ResolveSetting(IConfiguration? configuration, params string[] keys)
        {
            foreach (var key in keys)
            {
                var fromConfig = configuration?[key];
                if (!string.IsNullOrWhiteSpace(fromConfig))
                {
                    return fromConfig.Trim();
                }

                var fromEnv = Environment.GetEnvironmentVariable(key);
                if (!string.IsNullOrWhiteSpace(fromEnv))
                {
                    return fromEnv.Trim();
                }
            }

            return null;
        }

        private static bool IsNonProductionEnvironment(IConfiguration? configuration)
        {
            var env = configuration?["ASPNETCORE_ENVIRONMENT"];
            if (string.IsNullOrWhiteSpace(env))
            {
                env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
            }

            if (string.IsNullOrWhiteSpace(env))
            {
                return true;
            }

            return string.Equals(env, "Development", StringComparison.OrdinalIgnoreCase)
                   || string.Equals(env, "Testing", StringComparison.OrdinalIgnoreCase);
        }
    }
}
