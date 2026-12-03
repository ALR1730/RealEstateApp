using System.Text.Json;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace RealEstateApp.Presentation.WebApi.Health
{
    /// <summary>
    /// Serializa reportes de HealthCheck en JSON camelCase sin exponer detalles internos ni cadenas de conexión.
    /// </summary>
    public static class HealthCheckResponseWriter
    {
        private const string FailurePlaceholderDescription = "Check failed";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        public static Task WriteResponseAsync(HttpContext context, HealthReport report)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(report);

            context.Response.ContentType = "application/json; charset=utf-8";

            var payload = new
            {
                status = report.Status.ToString(),
                totalDurationMs = Math.Round(report.TotalDuration.TotalMilliseconds, 2),
                timestampUtc = DateTime.UtcNow,
                checks = report.Entries.Select(entry => new
                {
                    name = entry.Key,
                    status = entry.Value.Status.ToString(),
                    durationMs = Math.Round(entry.Value.Duration.TotalMilliseconds, 2),
                    description = entry.Value.Status == HealthStatus.Healthy
                        ? entry.Value.Description
                        : FailurePlaceholderDescription
                })
            };

            return context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
        }
    }
}
