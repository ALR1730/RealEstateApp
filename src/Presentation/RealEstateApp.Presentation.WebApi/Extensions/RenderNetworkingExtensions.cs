using Microsoft.AspNetCore.HostFiltering;
using Microsoft.AspNetCore.HttpOverrides;

namespace RealEstateApp.Presentation.WebApi.Extensions
{
    /// <summary>
    /// Extensiones de red y proxy reverso para despliegue en Render manteniendo endurecimiento de Host y TLS.
    /// </summary>
    public static class RenderNetworkingExtensions
    {
        private const int MaxHostnameLength = 253;
        private const int MaxDnsLabelLength = 63;

        private static readonly string[] RequiredLoopbackHosts = ["localhost", "127.0.0.1"];

        /// <summary>
        /// Valida estrictamente un hostname DNS externo sin wildcards, esquemas, puertos ni rutas.
        /// </summary>
        public static bool IsValidExternalHostname(string? hostname)
        {
            if (string.IsNullOrWhiteSpace(hostname))
            {
                return false;
            }

            var trimmed = hostname.Trim();
            if (trimmed.Length > MaxHostnameLength ||
                trimmed.StartsWith('.') ||
                trimmed.EndsWith('.') ||
                trimmed.Contains("..", StringComparison.Ordinal))
            {
                return false;
            }

            if (Uri.CheckHostName(trimmed) != UriHostNameType.Dns)
            {
                return false;
            }

            var labels = trimmed.Split('.');
            foreach (var label in labels)
            {
                if (!IsValidDnsLabel(label))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Combina los hosts configurados con loopback obligatorio y el hostname válido de Render sin duplicados.
        /// </summary>
        public static IReadOnlyList<string> ResolveAllowedHosts(
            string? configuredAllowedHosts,
            string? renderExternalHostname)
        {
            var resolved = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(configuredAllowedHosts))
            {
                var configuredEntries = configuredAllowedHosts.Split(';', StringSplitOptions.RemoveEmptyEntries);
                foreach (var entry in configuredEntries)
                {
                    var normalized = entry.Trim().ToLowerInvariant();
                    if (!string.IsNullOrEmpty(normalized) && seen.Add(normalized))
                    {
                        resolved.Add(normalized);
                    }
                }
            }

            foreach (var loopbackHost in RequiredLoopbackHosts)
            {
                if (seen.Add(loopbackHost))
                {
                    resolved.Add(loopbackHost);
                }
            }

            if (IsValidExternalHostname(renderExternalHostname))
            {
                var normalizedRenderHost = renderExternalHostname!.Trim().ToLowerInvariant();
                if (seen.Add(normalizedRenderHost))
                {
                    resolved.Add(normalizedRenderHost);
                }
            }

            return resolved;
        }

        /// <summary>
        /// Determina si la API corre detrás de un proxy reverso confiable (Render o configuración explícita).
        /// </summary>
        public static bool ShouldTrustReverseProxy(
            IConfiguration configuration,
            string? renderEnv = null,
            string? renderExternalHostname = null)
        {
            ArgumentNullException.ThrowIfNull(configuration);

            if (configuration.GetValue<bool>("ReverseProxy:TrustForwardedHeaders"))
            {
                return true;
            }

            var effectiveRenderEnv = renderEnv
                ?? configuration["RENDER"]
                ?? Environment.GetEnvironmentVariable("RENDER");

            if (string.Equals(effectiveRenderEnv?.Trim(), "true", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var effectiveRenderHost = renderExternalHostname
                ?? configuration["RENDER_EXTERNAL_HOSTNAME"]
                ?? Environment.GetEnvironmentVariable("RENDER_EXTERNAL_HOSTNAME");

            return IsValidExternalHostname(effectiveRenderHost);
        }

        /// <summary>
        /// Configura HostFilteringOptions conservando loopback y añadiendo RENDER_EXTERNAL_HOSTNAME validado.
        /// </summary>
        public static IServiceCollection AddRenderHostFiltering(
            this IServiceCollection services,
            IConfiguration configuration,
            string? renderExternalHostname = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            services.PostConfigure<HostFilteringOptions>(options =>
            {
                var effectiveRenderHost = renderExternalHostname
                    ?? configuration["RENDER_EXTERNAL_HOSTNAME"]
                    ?? Environment.GetEnvironmentVariable("RENDER_EXTERNAL_HOSTNAME");

                var resolvedHosts = ResolveAllowedHosts(configuration["AllowedHosts"], effectiveRenderHost);
                options.AllowedHosts.Clear();
                foreach (var host in resolvedHosts)
                {
                    options.AllowedHosts.Add(host);
                }
            });

            return services;
        }

        /// <summary>
        /// Configura ForwardedHeadersOptions para preservar esquema HTTPS y dirección IP detrás del proxy de Render.
        /// </summary>
        public static IServiceCollection AddReverseProxyForwardedHeaders(
            this IServiceCollection services,
            IConfiguration configuration,
            string? renderEnv = null,
            string? renderExternalHostname = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            ArgumentNullException.ThrowIfNull(configuration);

            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                options.ForwardLimit = 1;

                if (ShouldTrustReverseProxy(configuration, renderEnv, renderExternalHostname))
                {
                    options.KnownIPNetworks.Clear();
                    options.KnownProxies.Clear();
                }
            });

            return services;
        }

        private static bool IsValidDnsLabel(string label)
        {
            if (label.Length is 0 or > MaxDnsLabelLength)
            {
                return false;
            }

            if (label[0] == '-' || label[^1] == '-')
            {
                return false;
            }

            foreach (var ch in label)
            {
                if (!char.IsAsciiLetterOrDigit(ch) && ch != '-')
                {
                    return false;
                }
            }

            return true;
        }
    }
}
