using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using RealEstateApp.Core.Application;
using RealEstateApp.Core.Application.Interfaces.Services;
using RealEstateApp.Core.Application.Services;
using RealEstateApp.Infrastructure.Persistence;
using RealEstateApp.Infrastructure.Shared;
using RealEstateApp.Presentation.WebApi.Controllers.v1;
using Xunit;

namespace RealEstateApp.UnitTests.WebApi;

public class DependencyInjectionGraphTests
{
    private static ServiceProvider BuildApplicationServiceProvider()
    {
        var settings = new Dictionary<string, string?>
        {
            ["UseInMemoryDatabase"] = "true",
            ["ASPNETCORE_ENVIRONMENT"] = "Production",
            ["Storage:AllowLocalFallbackInProduction"] = "true",
            ["Payments:AllowDemoModeInProduction"] = "true",
            ["JWTSettings:Key"] = "di-graph-test-jwt-signing-key-minimum-32-chars!",
            ["JWTSettings:Issuer"] = "RealEstateAppWebApi",
            ["JWTSettings:Audience"] = "RealEstateAppClient"
        };

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.AddSingleton(Mock.Of<IHostApplicationLifetime>());
        services.AddLogging();
        services.AddMemoryCache();
        services.AddHttpContextAccessor();
        services.AddSignalR();
        services.AddApplicationLayer();
        services.AddPersistenceInfrastructure(configuration);
        services.AddSharedInfrastructure();

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });
    }

    [Fact]
    public async Task ServiceProvider_DebeResolverIPropertyServiceSinAmbiguedad_CuandoSeConstruyeGrafoCompletoDeDI()
    {
        // Arrange
        await using var provider = BuildApplicationServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        // Act
        var act = () => scope.ServiceProvider.GetRequiredService<IPropertyService>();

        // Assert
        var propertyService = act.Should().NotThrow().Subject;
        propertyService.Should().NotBeNull();
        propertyService.Should().BeOfType<PropertyService>();
    }

    [Fact]
    public async Task ServiceProvider_DebeActivarTodosLosControladoresV1SinErrores_CuandoSeConstruyeGrafoCompletoDeDI()
    {
        // Arrange
        const string v1ControllersNamespace = "RealEstateApp.Presentation.WebApi.Controllers.v1";

        await using var provider = BuildApplicationServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var controllerTypes = typeof(PropertiesController).Assembly
            .GetTypes()
            .Where(type => type is { IsClass: true, IsPublic: true, IsAbstract: false }
                           && typeof(ControllerBase).IsAssignableFrom(type)
                           && string.Equals(type.Namespace, v1ControllersNamespace, StringComparison.Ordinal))
            .OrderBy(type => type.Name, StringComparer.Ordinal)
            .ToList();

        controllerTypes.Count.Should().BeGreaterThanOrEqualTo(10);

        var activatedControllers = new List<object>();
        var activationFailures = new List<string>();

        // Act
        foreach (var controllerType in controllerTypes)
        {
            try
            {
                var controller = ActivatorUtilities.CreateInstance(scope.ServiceProvider, controllerType);
                controller.Should().BeOfType(controllerType);
                activatedControllers.Add(controller);
            }
            catch (Exception ex)
            {
                activationFailures.Add($"{controllerType.Name}: {ex.GetType().Name} - {ex.Message}");
            }
        }

        // Assert
        activationFailures.Should().BeEmpty();
        activatedControllers.Should().HaveCount(controllerTypes.Count);
    }

    [Fact]
    public async Task ServiceProvider_DebeResolverTodosLosServiciosDeAplicacion_CuandoSeValidaEnConstruccion()
    {
        // Arrange
        Type[] applicationServiceTypes =
        [
            typeof(IPropertyService),
            typeof(IAccountService),
            typeof(IOfferService),
            typeof(IAppointmentService),
            typeof(IChatService),
            typeof(IFavoriteService),
            typeof(ISubscriptionService),
            typeof(ICommissionService),
            typeof(IPropertyDocumentService),
            typeof(IAgentVerificationService),
            typeof(ILeadPipelineService),
            typeof(IPropertyValuationService),
            typeof(IAiSearchService),
            typeof(ICurrencyService),
            typeof(IPaymentService),
            typeof(IFileStorageService)
        ];

        applicationServiceTypes.Should().HaveCount(16);

        await using var provider = BuildApplicationServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var resolvedServices = new List<object>();
        var resolutionFailures = new List<string>();

        // Act
        foreach (var serviceType in applicationServiceTypes)
        {
            try
            {
                var service = scope.ServiceProvider.GetRequiredService(serviceType);
                service.Should().NotBeNull();
                resolvedServices.Add(service);
            }
            catch (Exception ex)
            {
                resolutionFailures.Add($"{serviceType.Name}: {ex.GetType().Name} - {ex.Message}");
            }
        }

        // Assert
        resolutionFailures.Should().BeEmpty();
        resolvedServices.Should().HaveCount(applicationServiceTypes.Length);
    }
}
