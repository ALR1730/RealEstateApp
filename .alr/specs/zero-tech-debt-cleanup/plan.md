# Spec ALPHA — Saneamiento Integral y Deuda Técnica Cero

## Alcance (Cero migraciones BD · Cero cambios de contrato REST)
- **NuGet (NU1902/NU1903):** `AutoMapper` `16.2.0` -> `16.3.0` (`RealEstateApp.Core.Application.csproj`) y `System.Security.Cryptography.Pkcs` `10.0.16` (`RealEstateApp.Infrastructure.Persistence.csproj`).
- **Compilador C# (CS8620/CS8604):** `AccountRefreshControllerTests.cs` y `PaymentsAndWebhooksControllerTests.cs`.
- **GitHub Actions:** `.github/workflows/ci-cd.yml` (`actions/checkout@v7`, `actions/setup-dotnet@v6`, `actions/setup-node@v7`).
- **Frontend ESLint (`--max-warnings=0`):** `eslint.config.js`, `package.json`, `src/api/services.ts` (0 `any`, 0 imports sin usar).

## Criterios de Aceptación (GIVEN / WHEN / THEN)
1. `dotnet list RealEstateApp.slnx package --vulnerable --include-transitive` reporta 0 paquetes vulnerables.
2. `dotnet build RealEstateApp.slnx --no-incremental` reporta 0 warnings y 0 errors.
3. `dotnet test RealEstateApp.slnx` pasa al 100%.
4. `npm run lint` (`--max-warnings=0`), `npm run build` (`tsc`), `npm run test` y `npm run test:e2e` pasan al 100% con 0 warnings y 0 errors.
5. CI GitHub Actions pasa en verde sin advertencias de Node.js 20.
