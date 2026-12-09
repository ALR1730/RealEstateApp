# Spec ALPHA — Corrección de Red y Proxy en Producción (Render)

## Alcance y Capas (BETA)
- **Migraciones de BD:** Ninguna.
- **Capas afectadas:**
  - `src/Presentation/RealEstateApp.Presentation.WebApi/Extensions/RenderNetworkingExtensions.cs` (nuevo)
  - `src/Presentation/RealEstateApp.Presentation.WebApi/Program.cs` (modificado)
  - `tests/RealEstateApp.UnitTests/WebApi/RenderNetworkingExtensionsTests.cs` (nuevo — TDD)
  - `.github/workflows/ci-cd.yml` (modificado — smoke test Docker con `RENDER=true` y `RENDER_EXTERNAL_HOSTNAME`)
  - `render.yaml` y `docs/INSTALACION_Y_DESPLIEGUE.md` (documentación)

## Firmas Exactas (`RenderNetworkingExtensions`)

Namespace: `RealEstateApp.Presentation.WebApi.Extensions`

```csharp
public static class RenderNetworkingExtensions
{
    public static bool IsValidExternalHostname(string? hostname);

    public static IReadOnlyList<string> ResolveAllowedHosts(
        string? configuredAllowedHosts,
        string? renderExternalHostname);

    public static bool ShouldTrustReverseProxy(
        IConfiguration configuration,
        string? renderEnv = null,
        string? renderExternalHostname = null);

    public static IServiceCollection AddRenderHostFiltering(
        this IServiceCollection services,
        IConfiguration configuration,
        string? renderExternalHostname = null);

    public static IServiceCollection AddReverseProxyForwardedHeaders(
        this IServiceCollection services,
        IConfiguration configuration,
        string? renderEnv = null,
        string? renderExternalHostname = null);
}
```

## Criterios de Aceptación (GIVEN / WHEN / THEN)

1. **Host de Render aceptado:**
   - GIVEN `AllowedHosts="localhost;127.0.0.1;api.realestateapp.com"` y `RENDER_EXTERNAL_HOSTNAME="realestateapp-api-g8h1.onrender.com"`,
   - WHEN se resuelve `HostFilteringOptions`,
   - THEN contiene el hostname de Render en minúsculas, conserva `localhost` y `127.0.0.1` (incluso si se omiten de `AllowedHosts`), y no duplica entradas (case-insensitive).

2. **Anti-Host-Header-Injection (DELTA):**
   - GIVEN un `RENDER_EXTERNAL_HOSTNAME` hostil (`*`, `*.onrender.com`, `https://api.onrender.com`, `evil.com/path`, `api.onrender.com:8080`, `bad host`, null/empty) o una petición con `Host: evil.example.com`,
   - WHEN se evalúa `IsValidExternalHostname` o `ResolveAllowedHosts`,
   - THEN el valor hostil se rechaza/descarta y no entra en `AllowedHosts` (nunca `*`).

3. **HTTPS y Cookie cross-site detrás de Render:**
   - GIVEN `RENDER=true` o `RENDER_EXTERNAL_HOSTNAME` válido o `ReverseProxy:TrustForwardedHeaders=true`,
   - WHEN se procesa `ForwardedHeadersMiddleware` con `ForwardedHeadersOptions` resuelto desde DI sobre una petición HTTP con `Connection.RemoteIpAddress=10.10.0.5`, `X-Forwarded-Proto: https` y `X-Forwarded-For: 203.0.113.42`,
   - THEN `ForwardedHeaders == (ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto)`, `ForwardLimit == 1`, `KnownProxies` y `KnownIPNetworks` están vacíos, `Request.IsHttps == true` y `Request.Scheme == "https"`.

4. **Anti-spoofing sin proxy:**
   - GIVEN entorno sin Render y sin `ReverseProxy:TrustForwardedHeaders=true`,
   - WHEN se procesa `ForwardedHeadersMiddleware` con `Connection.RemoteIpAddress=10.10.0.5` y `X-Forwarded-Proto: https`,
   - THEN `ForwardLimit == 1`, `KnownProxies` / `KnownIPNetworks` conservan las restricciones de loopback por defecto, y `Request.IsHttps` permanece `false`.
