using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HostFiltering;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using RealEstateApp.Presentation.WebApi.Extensions;
using Xunit;

namespace RealEstateApp.UnitTests.WebApi;

public class RenderNetworkingExtensionsTests
{
    private static IConfiguration BuildConfiguration(params (string Key, string? Value)[] entries)
    {
        var dictionary = entries.ToDictionary(pair => pair.Key, pair => pair.Value);
        return new ConfigurationBuilder()
            .AddInMemoryCollection(dictionary)
            .Build();
    }

    [Fact]
    public void ResolveAllowedHosts_DebeAgregarHostnameDeRenderYPreservarLoopback_CuandoSeOmiteLoopbackEnConfiguracion()
    {
        // Arrange
        var configuredAllowedHosts = "api.realestateapp.com";
        var renderExternalHostname = "realestateapp-api-g8h1.onrender.com";

        // Act
        var result = RenderNetworkingExtensions.ResolveAllowedHosts(configuredAllowedHosts, renderExternalHostname);

        // Assert
        result.Should().Contain("realestateapp-api-g8h1.onrender.com");
        result.Should().Contain("localhost");
        result.Should().Contain("127.0.0.1");
        result.Should().Contain("api.realestateapp.com");
    }

    [Fact]
    public void ResolveAllowedHosts_DebeDeduplicarCaseInsensitiveYNormalizarHostnameDeRender_CuandoHayDuplicados()
    {
        // Arrange
        var configuredAllowedHosts = "LOCALHOST;localhost;127.0.0.1;API.RealEstateApp.com;api.realestateapp.com";
        var renderExternalHostname = "RealEstateApp-API-g8h1.onrender.com";

        // Act
        var result = RenderNetworkingExtensions.ResolveAllowedHosts(configuredAllowedHosts, renderExternalHostname);

        // Assert
        result.Should().Contain("realestateapp-api-g8h1.onrender.com");
        result.Should().Contain("localhost");
        result.Should().Contain("127.0.0.1");
        result.Count(h => string.Equals(h, "localhost", StringComparison.OrdinalIgnoreCase)).Should().Be(1);
        result.Count(h => string.Equals(h, "api.realestateapp.com", StringComparison.OrdinalIgnoreCase)).Should().Be(1);
        result.Count(h => string.Equals(h, "realestateapp-api-g8h1.onrender.com", StringComparison.OrdinalIgnoreCase)).Should().Be(1);
    }

    [Fact]
    public void ResolveAllowedHosts_DebePreservarLoopback_CuandoConfiguracionYRenderSonNulos()
    {
        // Arrange
        string? configuredAllowedHosts = null;
        string? renderExternalHostname = null;

        // Act
        var result = RenderNetworkingExtensions.ResolveAllowedHosts(configuredAllowedHosts, renderExternalHostname);

        // Assert
        result.Should().BeEquivalentTo(["localhost", "127.0.0.1"]);
    }

    [Theory]
    [InlineData("realestateapp-api-g8h1.onrender.com")]
    [InlineData("api.realestateapp.com")]
    [InlineData("localhost")]
    public void IsValidExternalHostname_DebeRetornarTrue_CuandoHostnameEsValido(string hostname)
    {
        // Arrange & Act
        var result = RenderNetworkingExtensions.IsValidExternalHostname(hostname);

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("*")]
    [InlineData("*.onrender.com")]
    [InlineData("https://api.onrender.com")]
    [InlineData("evil.com/path")]
    [InlineData("api.onrender.com:8080")]
    [InlineData("bad host")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void IsValidExternalHostname_DebeRetornarFalse_CuandoHostnameEsHostilOInvalido(string? hostileHostname)
    {
        // Arrange & Act
        var result = RenderNetworkingExtensions.IsValidExternalHostname(hostileHostname);

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("*")]
    [InlineData("*.onrender.com")]
    [InlineData("https://api.onrender.com")]
    [InlineData("evil.com/path")]
    [InlineData("api.onrender.com:8080")]
    [InlineData("bad host")]
    [InlineData(null)]
    [InlineData("")]
    public void ResolveAllowedHosts_DebeDescartarHostnameDeRenderHostilOInvalido_CuandoSeIntentaInyeccion(string? hostileHostname)
    {
        // Arrange
        var configuredAllowedHosts = "api.realestateapp.com";

        // Act
        var result = RenderNetworkingExtensions.ResolveAllowedHosts(configuredAllowedHosts, hostileHostname);

        // Assert
        result.Should().NotContain("*");
        if (!string.IsNullOrWhiteSpace(hostileHostname))
        {
            result.Should().NotContain(hostileHostname);
        }

        result.Should().Contain("localhost");
        result.Should().Contain("127.0.0.1");
        result.Should().Contain("api.realestateapp.com");
    }

    [Fact]
    public void AddRenderHostFiltering_DebeConfigurarHostFilteringOptionsConRenderYLoopbackExcluyendoHostiles_CuandoSeResuelveDesdeDI()
    {
        // Arrange
        var configuration = BuildConfiguration(
            ("AllowedHosts", "api.realestateapp.com"),
            ("RENDER_EXTERNAL_HOSTNAME", "realestateapp-api-g8h1.onrender.com"));

        var services = new ServiceCollection();
        services.AddOptions();
        services.AddRenderHostFiltering(configuration);

        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<HostFilteringOptions>>().Value;

        // Assert
        options.AllowedHosts.Should().Contain("realestateapp-api-g8h1.onrender.com");
        options.AllowedHosts.Should().Contain("localhost");
        options.AllowedHosts.Should().Contain("127.0.0.1");
        options.AllowedHosts.Should().Contain("api.realestateapp.com");
        options.AllowedHosts.Should().NotContain("*");
    }

    [Theory]
    [InlineData("*")]
    [InlineData("*.onrender.com")]
    [InlineData("https://api.onrender.com")]
    [InlineData("evil.com/path")]
    [InlineData("api.onrender.com:8080")]
    [InlineData("bad host")]
    public void AddRenderHostFiltering_DebeExcluirEntradasHostilesDeRender_CuandoSePasaHostnameMalicioso(string hostileHostname)
    {
        // Arrange
        var configuration = BuildConfiguration(("AllowedHosts", "api.realestateapp.com"));

        var services = new ServiceCollection();
        services.AddOptions();
        services.AddRenderHostFiltering(configuration, hostileHostname);

        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<HostFilteringOptions>>().Value;

        // Assert
        options.AllowedHosts.Should().NotContain("*");
        options.AllowedHosts.Should().NotContain(hostileHostname);
        options.AllowedHosts.Should().Contain("localhost");
        options.AllowedHosts.Should().Contain("127.0.0.1");
    }

    [Fact]
    public void AddRenderHostFiltering_NoDebeFallar_CuandoAllowedHostsPrevioEsUnArregloSoloLectura()
    {
        // Arrange
        var configuration = BuildConfiguration(("AllowedHosts", "api.realestateapp.com"));
        var services = new ServiceCollection();
        services.AddOptions();
        services.Configure<HostFilteringOptions>(opts => opts.AllowedHosts = ["api.realestateapp.com"]);
        services.AddRenderHostFiltering(configuration, "realestateapp-api-g8h1.onrender.com");

        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<HostFilteringOptions>>().Value;

        // Assert
        options.AllowedHosts.Should().Contain("realestateapp-api-g8h1.onrender.com");
        options.AllowedHosts.Should().Contain("localhost");
        options.AllowedHosts.Should().Contain("127.0.0.1");
    }

    [Theory]
    [InlineData("true", null, null)]
    [InlineData(null, "realestateapp-api-g8h1.onrender.com", null)]
    [InlineData(null, null, "true")]
    public void ShouldTrustReverseProxy_DebeRetornarTrue_CuandoEstaDetrasDeRenderOProxyConfiable(
        string? renderEnv,
        string? renderExternalHostname,
        string? trustForwardedHeaders)
    {
        // Arrange
        var configuration = BuildConfiguration(("ReverseProxy:TrustForwardedHeaders", trustForwardedHeaders));

        // Act
        var result = RenderNetworkingExtensions.ShouldTrustReverseProxy(configuration, renderEnv, renderExternalHostname);

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData("false", null, "false")]
    [InlineData(null, "*.onrender.com", "false")]
    public void ShouldTrustReverseProxy_DebeRetornarFalse_CuandoNoHayProxyConfiable(
        string? renderEnv,
        string? renderExternalHostname,
        string? trustForwardedHeaders)
    {
        // Arrange
        var configuration = BuildConfiguration(("ReverseProxy:TrustForwardedHeaders", trustForwardedHeaders));

        // Act
        var result = RenderNetworkingExtensions.ShouldTrustReverseProxy(configuration, renderEnv, renderExternalHostname);

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("true", null, null)]
    [InlineData(null, "realestateapp-api-g8h1.onrender.com", null)]
    [InlineData(null, null, "true")]
    public void AddReverseProxyForwardedHeaders_DebeLimpiarKnownProxiesYRedesYHabilitarForwardedHeaders_CuandoConfianzaDeProxyEstaActiva(
        string? renderEnv,
        string? renderExternalHostname,
        string? trustForwardedHeaders)
    {
        // Arrange
        var configuration = BuildConfiguration(("ReverseProxy:TrustForwardedHeaders", trustForwardedHeaders));
        var services = new ServiceCollection();
        services.AddOptions();
        services.AddReverseProxyForwardedHeaders(configuration, renderEnv, renderExternalHostname);

        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        // Assert
        options.ForwardedHeaders.Should().Be(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
        options.ForwardLimit.Should().Be(1);
        options.KnownProxies.Should().BeEmpty();
        options.KnownIPNetworks.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    public void AddReverseProxyForwardedHeaders_DebeConservarRestriccionesDeLoopback_CuandoNoEstaDetrasDeProxy(string? trustForwardedHeaders)
    {
        // Arrange
        var configuration = BuildConfiguration(("ReverseProxy:TrustForwardedHeaders", trustForwardedHeaders));
        var services = new ServiceCollection();
        services.AddOptions();
        services.AddReverseProxyForwardedHeaders(configuration, renderEnv: null, renderExternalHostname: null);

        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        // Assert
        options.ForwardLimit.Should().Be(1);
        (options.KnownProxies.Count + options.KnownIPNetworks.Count).Should().BeGreaterThan(0);
    }

    [Theory]
    [InlineData("true", null, null)]
    [InlineData(null, "realestateapp-api-g8h1.onrender.com", null)]
    [InlineData(null, null, "true")]
    public async Task ForwardedHeadersMiddleware_DebeEstablecerHttpsYSchemeHttps_CuandoConfianzaDeProxyEstaActiva(
        string? renderEnv,
        string? renderExternalHostname,
        string? trustForwardedHeaders)
    {
        // Arrange
        var configuration = BuildConfiguration(("ReverseProxy:TrustForwardedHeaders", trustForwardedHeaders));
        var services = new ServiceCollection();
        services.AddOptions();
        services.AddReverseProxyForwardedHeaders(configuration, renderEnv, renderExternalHostname);

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<ForwardedHeadersOptions>>();
        var middleware = new ForwardedHeadersMiddleware(_ => Task.CompletedTask, NullLoggerFactory.Instance, options);

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "http";
        httpContext.Connection.RemoteIpAddress = IPAddress.Parse("10.10.0.5");
        httpContext.Request.Headers["X-Forwarded-Proto"] = "https";
        httpContext.Request.Headers["X-Forwarded-For"] = "203.0.113.42";

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.Request.IsHttps.Should().BeTrue();
        httpContext.Request.Scheme.Should().Be("https");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    public async Task ForwardedHeadersMiddleware_DebeMantenerIsHttpsEnFalse_CuandoConfianzaDeProxyEstaDeshabilitada(string? trustForwardedHeaders)
    {
        // Arrange
        var configuration = BuildConfiguration(("ReverseProxy:TrustForwardedHeaders", trustForwardedHeaders));
        var services = new ServiceCollection();
        services.AddOptions();
        services.AddReverseProxyForwardedHeaders(configuration, renderEnv: null, renderExternalHostname: null);

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<ForwardedHeadersOptions>>();
        var middleware = new ForwardedHeadersMiddleware(_ => Task.CompletedTask, NullLoggerFactory.Instance, options);

        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "http";
        httpContext.Connection.RemoteIpAddress = IPAddress.Parse("10.10.0.5");
        httpContext.Request.Headers["X-Forwarded-Proto"] = "https";
        httpContext.Request.Headers["X-Forwarded-For"] = "203.0.113.42";

        // Act
        await middleware.Invoke(httpContext);

        // Assert
        httpContext.Request.IsHttps.Should().BeFalse();
        httpContext.Request.Scheme.Should().Be("http");
    }
}
