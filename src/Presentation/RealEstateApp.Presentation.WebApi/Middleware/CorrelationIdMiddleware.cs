using System.Text.RegularExpressions;
using Serilog.Context;

namespace RealEstateApp.Presentation.WebApi.Middleware
{
    /// <summary>
    /// Propaga y sanea la cabecera X-Correlation-Id en cada solicitud HTTP para trazabilidad distribuida en Serilog.
    /// </summary>
    public class CorrelationIdMiddleware
    {
        public const string HeaderName = "X-Correlation-Id";
        public const int MaxHeaderLength = 64;

        private static readonly Regex AllowedCorrelationIdRegex = new("^[a-zA-Z0-9._-]+$", RegexOptions.Compiled);
        private readonly RequestDelegate _next;

        public CorrelationIdMiddleware(RequestDelegate next)
        {
            _next = next ?? throw new ArgumentNullException(nameof(next));
        }

        public static string ResolveCorrelationId(string? incomingHeader)
        {
            if (string.IsNullOrWhiteSpace(incomingHeader))
            {
                return Guid.NewGuid().ToString("N");
            }

            var trimmed = incomingHeader.Trim();
            if (trimmed.Length > MaxHeaderLength || !AllowedCorrelationIdRegex.IsMatch(trimmed))
            {
                return Guid.NewGuid().ToString("N");
            }

            return trimmed;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            var incomingHeader = context.Request.Headers.TryGetValue(HeaderName, out var headerValues)
                ? headerValues.FirstOrDefault()
                : null;

            var correlationId = ResolveCorrelationId(incomingHeader);

            context.TraceIdentifier = correlationId;
            context.Response.Headers[HeaderName] = correlationId;
            context.Response.OnStarting(() =>
            {
                if (!context.Response.Headers.ContainsKey(HeaderName))
                {
                    context.Response.Headers[HeaderName] = correlationId;
                }
                return Task.CompletedTask;
            });

            using (LogContext.PushProperty("CorrelationId", correlationId))
            using (LogContext.PushProperty("RequestPath", context.Request.Path.Value ?? string.Empty))
            {
                await _next(context);
            }
        }
    }
}
