# Spec ALPHA — Resolución de Constructor Ambiguo de `PropertyService` y Blindaje del Grafo DI

## Alcance y Capas (BETA)
- **Migraciones de BD:** Ninguna.
- **Archivos afectados:**
  - `src/Core/RealEstateApp.Core.Application/Services/PropertyService.cs` (modificado)
  - `tests/RealEstateApp.UnitTests/WebApi/DependencyInjectionGraphTests.cs` (nuevo — TDD)
  - `tests/RealEstateApp.UnitTests/Services/OfferAndOwnerTransactionsTests.cs` (actualizado al constructor único DI)
  - `tests/RealEstateApp.UnitTests/Services/PropertyServiceTests.cs` (actualizado al constructor único DI)
  - `.github/workflows/ci-cd.yml` (modificado — smoke check Docker `GET /api/v1/properties`)

## Requisito de Diseño (SRP / Inyección de Dependencias)
- `Microsoft.Extensions.DependencyInjection` (`CallSiteFactory`) ignora `[ActivatorUtilitiesConstructor]` cuando existen dos constructores públicos de igual longitud (12 parámetros). Por ello `RealEstateApp.Core.Application.Services.PropertyService` DEBE exponer **un único constructor público** (el de DI que recibe `IPropertyImageService` e `IPropertyEnrichmentService`), eliminando la sobrecarga heredada y actualizando los 2 call sites en tests unitarios (`OfferAndOwnerTransactionsTests` y `PropertyServiceTests`).

## Criterios de Aceptación (GIVEN / WHEN / THEN)

1. **Resolución inequívoca de `IPropertyService`:**
   - GIVEN el `ServiceProvider` armado con `AddApplicationLayer()`, `AddPersistenceInfrastructure(inMemoryConfig)`, `AddSharedInfrastructure()`, `AddMemoryCache()`, `AddLogging()`, `AddHttpContextAccessor()`, `AddSignalR()` e `IConfiguration` (`UseInMemoryDatabase="true"`, `ASPNETCORE_ENVIRONMENT="Production"`, `Storage:AllowLocalFallbackInProduction="true"`, `Payments:AllowDemoModeInProduction="true"`, `JWTSettings:Key="di-graph-test-jwt-signing-key-minimum-32-chars!"`, `JWTSettings:Issuer="RealEstateAppWebApi"`, `JWTSettings:Audience="RealEstateAppClient"`),
   - WHEN se resuelve `IPropertyService` dentro de un scope real (`CreateAsyncScope()`),
   - THEN retorna una instancia válida de `PropertyService` sin lanzar `InvalidOperationException` por constructores ambiguos.

2. **Activación completa de todos los controladores `v1`:**
   - GIVEN `ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true }`,
   - WHEN se enumeran por reflexión todos los controladores públicos no abstractos que heredan de `ControllerBase` en `RealEstateApp.Presentation.WebApi.Controllers.v1` y se activan vía `ActivatorUtilities.CreateInstance(scope.ServiceProvider, controllerType)`,
   - THEN se encuentran al menos 10 controladores y todos (`PropertiesController`, `AccountController`, etc.) se instancian sin excepciones.

3. **Resolución de todos los servicios de aplicación:**
   - GIVEN el mismo grafo DI construido con `ValidateScopes = true` y `ValidateOnBuild = true`,
   - WHEN se resuelven dentro de un scope `IPropertyService`, `IAccountService`, `IOfferService`, `IAppointmentService`, `IChatService`, `IFavoriteService`, `ISubscriptionService`, `ICommissionService`, `IPropertyDocumentService`, `IAgentVerificationService`, `ILeadPipelineService`, `IPropertyValuationService`, `IAiSearchService`, `ICurrencyService`, `IPaymentService` e `IFileStorageService`,
   - THEN todos se resuelven sin errores.
