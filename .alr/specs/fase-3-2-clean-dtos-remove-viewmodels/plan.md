# Contrato ALPHA — Sub-PR 3.2: Frontera BETA Pura (Erradicación de `ViewModels` en `Core.Application`)

> **Rama:** `refactor/fase-3-2-clean-dtos-remove-viewmodels`  
> **Base:** `main` (`8b17ec913aee0e2dbb3efa3e84d537fcae50e691`)  
> **Migraciones de BD:** **Ninguna** (`0` cambios de esquema ni alteración de contratos JSON `camelCase`)  
> **Protocolos:** `ALPHA` · `BETA` · `ZETA` · `alr-qa-tdd`

---

## 1. Alcance y Reglas de Frontera Limpia (`BETA`)

1. **Prohibición de `ViewModels` en `Core.Application`:**
   - Eliminar el directorio `src/Core/RealEstateApp.Core.Application/ViewModels/`.
   - El ensamblado `RealEstateApp.Core.Application` (`typeof(RealEstateApp.Core.Application.ServiceRegistration).Assembly`) debe contener **`0` tipos** cuyo `Namespace` contenga `".ViewModels"` y **`0` tipos** cuyo `Name` termine en `"ViewModel"`.
2. **Migración exacta (`45` archivos):**
   - **9 archivos legacy sin referencias externas (`0` usos):** eliminar (`EditDeveloperViewModel`, `LoginViewModel`, `RegisterViewModel`, `AgentPropertyFilterViewModel`, `PropertyAppointmentViewModel`, `MortgageSimulationResultViewModel`, `MortgageSimulationViewModel`, `CounterOfferViewModel`, `ReassignPropertyViewModel`).
   - **3 archivos ya nombrados como DTO:** mover de `ViewModels/*` a `DTOs/*` actualizando namespace (`BuyAbilityDtos.cs`, `LeadPipelineDtos.cs`, `ValuationResultDto.cs`).
   - **33 archivos activos:** mover de `ViewModels/{Modulo}` a `DTOs/{Modulo}` con sufijos `*Request` (entrada/filtro), `*Response` o `*Dto` (salida/auxiliar sin colisionar con DTOs ya existentes: `AgentResponse`, `ImprovementResponse`, `OfferDto`, `PropertyResponse`, `PropertyTypeResponse`, `SaleTypeResponse`, `PropertyTypeDropdownDto`, `SaleTypeDropdownDto`, `ImprovementDropdownDto`, `ProvinceDropdownDto`, `MunicipalityDropdownDto`, `AgentDropdownDto`).
   - Preservar intactos todos los nombres de propiedades C#, atributos `[JsonIgnore]`, `[JsonPropertyName]` y `DataAnnotations`.

---

## 2. Criterios de Aceptación (`GIVEN / WHEN / THEN`)

1. **Test de Frontera Arquitectónica (`Architecture/CleanArchitectureDtoBoundariesTests.cs`):**
   - **GIVEN** el ensamblado `typeof(RealEstateApp.Core.Application.ServiceRegistration).Assembly` y la raíz del repositorio,
   - **WHEN** se inspeccionan todos los tipos del ensamblado por reflexión y se verifica la estructura de carpetas en `src/Core/RealEstateApp.Core.Application/`,
   - **THEN** no existe ningún tipo en namespace `*.ViewModels*`, ningún tipo con sufijo `*ViewModel` en `Core.Application`, y no existe la carpeta `ViewModels/`.
2. **Integridad de Solución Completa:**
   - **GIVEN** la migración actualizada en `Core.Application`, `Infrastructure.Persistence`, `Presentation.WebApi` y `UnitTests`,
   - **WHEN** se ejecutan `dotnet build RealEstateApp.slnx --no-incremental`, `dotnet format RealEstateApp.slnx analyzers --verify-no-changes --severity error` y `dotnet test RealEstateApp.slnx`,
   - **THEN** finalizan con `0` errors, `0` warnings y `100%` de tests aprobados.
