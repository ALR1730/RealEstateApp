# Guía de Instalación, Configuración y Despliegue — RealEstateApp

Esta guía cubre la ejecución local del ecosistema desacoplado (`.NET 10 Web API` + `React 18 SPA`) y el despliegue continuo en producción (**Render + Neon PostgreSQL + GitHub Actions**).

---

## 1. Prerrequisitos Locales

1. **.NET 10 SDK** (`10.0.x`)
2. **Node.js 20+** y `npm`
3. **Base de datos (según modo):**
   - **Desarrollo rápido:** no requiere motor externo (`UseInMemoryDatabase: true` en `appsettings.Development.json`).
   - **SQL Server:** LocalDB, Express o SQL Server estándar (migraciones EF Core vía `MigrateAsync()`).
   - **PostgreSQL / Neon:** URL `postgresql://...` en `DATABASE_URL` (esquema inicializado vía `EnsureCreatedAsync()`).

---

## 2. Resolución de Base de Datos (`DatabaseConnectionResolver`)

La capa `Infrastructure.Persistence` selecciona proveedor en este orden estricto:
1. Si `UseInMemoryDatabase == true` → **EF Core InMemory**.
2. Si existe `DATABASE_URL` (o `DATABASE_URL_INTERNAL`) con formato `postgres://`, `postgresql://` o `Host=` → **PostgreSQL (`UseNpgsql`)**.
3. En otro caso → **SQL Server (`UseSqlServer` + NetTopologySuite)** usando `ConnectionStrings:DefaultConnection`.

> Para URLs de **Neon PostgreSQL**, `PostgresConnectionStringParser` normaliza automáticamente `sslmode` (`require`, `verify-ca`, `verify-full`) y `channel_binding` (`disable`, `prefer`, `require`) sin deshabilitar validación de certificados por defecto.

---

## 3. Ejecución en Entorno Local

### 3.1 Clonar repositorio
```powershell
git clone https://github.com/ALR1730/RealEstateApp.git
cd RealEstateApp
```

### 3.2 Backend (`.NET 10 Web API`)
En `Development`, `appsettings.Development.json` activa InMemory automáticamente. Si deseas probar contra SQL Server o Neon en local, configura User Secrets:

```powershell
cd src/Presentation/RealEstateApp.Presentation.WebApi
dotnet user-secrets set "JWTSettings:Key" "REEMPLAZAR_CON_CLAVE_SECRETA_MINIMO_32_CARACTERES"
# Opcional si desactivas UseInMemoryDatabase en Development:
dotnet user-secrets set "DATABASE_URL" "postgresql://usuario:password@host.neon.tech/neondb?sslmode=verify-full&channel_binding=require"
```

Para compilar y ejecutar desde la raíz:
```powershell
dotnet build RealEstateApp.slnx
dotnet run --project src/Presentation/RealEstateApp.Presentation.WebApi
```
- **Web API:** `http://localhost:5196`
- **Swagger UI:** `http://localhost:5196/swagger`

### 3.3 Frontend (`ClientApp` React SPA)
```powershell
cd src/Presentation/RealEstateApp.ClientApp
npm install
npm run dev
```
- **SPA Local:** `http://localhost:5173` (el proxy de Vite reenvía `/api`, `/hubs` y `/images` hacia `localhost:5196`).

---

## 4. Pruebas y Calidad de Código

```powershell
# Backend (.NET 10 xUnit)
dotnet test RealEstateApp.slnx

# Frontend (ESLint + TypeScript/Vite Build + Vitest)
cd src/Presentation/RealEstateApp.ClientApp
npm run lint
npm run build
npm run test
```

---

## 5. Despliegue en Producción (Render + Neon + GitHub Actions)

La arquitectura productiva activa utiliza:
- **Base de datos:** **Neon PostgreSQL** externa (tier gratuito sin expiración de 30 días). *(Nota: `render.yaml` conserva el blueprint base de referencia).*
- **Backend (`realestateapp-api`):** Web Service Docker (`.NET 10`, `Dockerfile` multi-stage en puerto dinámico `PORT`, actualmente en `https://realestateapp-api-g8h1.onrender.com`).
- **Frontend (`realestateapp-client`):** Static Site publicado desde `src/Presentation/RealEstateApp.ClientApp/dist` en `https://realestateapp-client.onrender.com`.

### Variables de entorno requeridas en `realestateapp-api` (Render)
| Variable | Valor / Descripción |
| :--- | :--- |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `DATABASE_URL` | Connection string `postgresql://...` provisto por Neon |
| `FRONTEND_URL` | `https://realestateapp-client.onrender.com` *(esquema `https://` obligatorio para CORS)* |
| `AllowedHosts` | Opcional: el API agrega automáticamente `RENDER_EXTERNAL_HOSTNAME` (validado sin wildcards) y preserva `localhost`/`127.0.0.1`. Si usas dominio propio, añádelo separado por `;` |
| *(Proxy TLS Render)* | El API habilita `ForwardedHeaders` (`X-Forwarded-Proto` y `X-Forwarded-For`) al detectar `RENDER=true` o `RENDER_EXTERNAL_HOSTNAME`, garantizando `HSTS` y cookies `HttpOnly; Secure; SameSite=None` |
| `JWTSettings__Key` | Secreto aleatorio de **mínimo 32 caracteres** (el API falla al arrancar si falta) |
| `JWTSettings__Issuer` | `RealEstateAppWebApi` |
| `JWTSettings__Audience` | `RealEstateAppClient` |
| `JWTSettings__DurationInMinutes` | `60` (o valor operativo deseado) |
| `SeedInitialData` | `"true"` solo en el primer despliegue sobre BD vacía; luego `"false"` |
| `EnableSwaggerInProduction` | `"false"` recomendado en producción (`"true"` solo para depuración) |

### Variables de entorno en `realestateapp-client` (Render)
- `VITE_API_URL`: `https://realestateapp-api-g8h1.onrender.com/api/v1`

### CI/CD Automático (`.github/workflows/ci-cd.yml`)
Cada `push` o `pull_request` hacia `main` ejecuta:
1. `Backend (.NET 10) - Build & Test` (`dotnet restore`, `build -c Release`, `dotnet test`)
2. `Frontend (React 18 + Vite) - Lint, Test & Build` (`npm run lint`, `npm run test`, `npm run build`)
3. `Deploy to Render` (en `push` a `main` o `workflow_dispatch`): dispara automáticamente los webhooks configurados en GitHub Secrets:
   - `RENDER_DEPLOY_HOOK_BACKEND`
   - `RENDER_DEPLOY_HOOK_FRONTEND`
