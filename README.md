# RealEstateApp — Plataforma de Gestión e Intermediación Inmobiliaria

[![Backend](https://img.shields.io/badge/Backend-.NET%2010%20Web%20API-purple.svg)](https://dotnet.microsoft.com/)
[![Frontend](https://img.shields.io/badge/Frontend-React%2018%20%2F%20Vite%20%2F%20Tailwind-cyan.svg)](https://react.dev/)
[![Database](https://img.shields.io/badge/DB-Neon%20PostgreSQL%20%7C%20SQL%20Server-blue.svg)](docs/INSTALACION_Y_DESPLIEGUE.md)
[![CI](https://img.shields.io/badge/Tests-496%20xUnit%20%2B%20126%20Vitest-brightgreen.svg)](docs/FICHA_TECNICA.md)

**RealEstateApp** es una plataforma transaccional inmobiliaria diseñada para el mercado de República Dominicana (moneda base `RD$` con conversión visual `DOP/USD`), construida con arquitectura **Clean Onion** en **.NET 10** y una **SPA en React 18 + TypeScript + Tailwind CSS**.

- **Aplicación en Producción (Frontend):** https://realestateapp-client.onrender.com
- **API en Producción (Backend):** https://realestateapp-api-g8h1.onrender.com

---

## Arquitectura de la Solución

```text
RealEstateApp/
├── src/
│   ├── Core/
│   │   ├── RealEstateApp.Core.Domain/            # 26 entidades puras, invariantes, excepciones y Result<T>
│   │   └── RealEstateApp.Core.Application/       # Casos de uso (25 servicios + AiSearch modular), DTOs y motor hipotecario
│   ├── Infrastructure/
│   │   ├── RealEstateApp.Infrastructure.Persistence/ # EF Core 10 (PostgreSQL Npgsql / SQL Server / InMemory), UoW atómico y seeds
│   │   └── RealEstateApp.Infrastructure.Shared/      # Almacenamiento local, validación magic-bytes, SMTP opcional y cultura es-DO
│   └── Presentation/
│       ├── RealEstateApp.Presentation.WebApi/    # API REST /api/v1/* (25 controladores), JWT Bearer, RFC 7807 y SignalR
│       └── RealEstateApp.ClientApp/              # SPA React 18 + Vite 6 + TypeScript + Tailwind CSS (57 páginas)
├── tests/
│   └── RealEstateApp.UnitTests/                  # 53 archivos de pruebas xUnit + Moq + FluentAssertions (496 ejecuciones)
├── docs/                                         # Documentación canónica y especificaciones originales
└── .alr/specs/                                   # Contratos de ingeniería y roadmap técnico (Fases 0–3)
```

---

## Capacidades Implementadas

- **Cierre Transaccional Atómico y Concurrencia Optimista:** Al aceptar una oferta o contraoferta vía `IUnitOfWork.ExecuteTransactionAsync`, el sistema marca la propiedad como vendida, rechaza ofertas competidoras en cascada, registra la comisión del agente y valida `RowVersion` para evitar condiciones de carrera.
- **Portales por Rol (5 Roles):** `Admin`, `Agent`, `Client`, `Owner` (cupo máximo de 2 propiedades) y `Developer` (consulta y mantenimiento de catálogos vía API).
- **Herramientas Financieras y Comerciales:** Simulador hipotecario francés (`RD$`), evaluador de capacidad crediticia (`BuyAbility`), valuación AVM por comparables, pipeline Kanban de prospectos (`Leads`), búsqueda asistida por reglas NLP (`AiSearch`), historial de precios, mapa interactivo con Leaflet/OSM, favoritos, comparación de inmuebles y búsquedas guardadas.
- **Tiempo Real y Seguridad:** Chat directo cliente-agente sobre SignalR (`/hubs/chat`), autenticación JWT Bearer, mitigación BOLA/IDOR, filtro global de errores RFC 7807 (`ProblemDetails`) y validación de archivos con triple barrera (tamaño, extensión/MIME y magic bytes).

Para conocer en detalle qué integraciones son completas y cuáles operan como simulación o configuración opcional (ej. pasarela de pagos, SMTP, `NotificationHub`, NLP por reglas), consulta la sección de alcance en [FICHA_TECNICA.md](docs/FICHA_TECNICA.md).

---

## Documentación Oficial

| Documento | Propósito |
| :--- | :--- |
| [FICHA_TECNICA.md](docs/FICHA_TECNICA.md) | Stack exacto, arquitectura Onion, reglas de negocio, catálogo API y estado honesto de integraciones. |
| [INSTALACION_Y_DESPLIEGUE.md](docs/INSTALACION_Y_DESPLIEGUE.md) | Configuración local (InMemory, SQL Server, PostgreSQL), Docker, Neon y CI/CD automático hacia Render. |
| [GUIA_DEMO_Y_PRUEBAS.md](docs/GUIA_DEMO_Y_PRUEBAS.md) | Cuentas sembradas para demo, datos iniciales y comandos de pruebas Backend/Frontend. |
| [PRESENTACION_EJECUTIVA.md](docs/PRESENTACION_EJECUTIVA.md) | Propuesta comercial y resumen funcional para clientes y directivos. |
| [ROADMAP.md](docs/ROADMAP.md) | Estado real de Fases 0–3 y cierre de brechas técnicas. |
| [AGENTS.md](AGENTS.md) | Convenciones de código, comandos verificables y reglas arquitectónicas para el equipo/agentes. |
| [docs/specs/](docs/specs/) | Especificaciones PDF originales del proyecto y mejoras V2. |
| [.alr/specs/turing-upgrade/plan.md](.alr/specs/turing-upgrade/plan.md) | Plan maestro de ingeniería Grado Turing y contratos por fase. |

---

## Inicio Rápido Local

### 1. Backend (.NET 10 Web API)
En entorno `Development`, `UseInMemoryDatabase` viene habilitado por defecto en `appsettings.Development.json`.

```powershell
dotnet build RealEstateApp.slnx
dotnet run --project src/Presentation/RealEstateApp.Presentation.WebApi
```
- **API:** `http://localhost:5196` · **Swagger UI:** `http://localhost:5196/swagger`

### 2. Frontend (React 18 SPA)
```powershell
cd src/Presentation/RealEstateApp.ClientApp
npm install
npm run dev
```
- **Web SPA:** `http://localhost:5173`

### 3. Verificación (Tests y Lint)
```powershell
# Backend (.NET xUnit)
dotnet test RealEstateApp.slnx

# Frontend (ESLint + TypeScript/Vite + Vitest)
cd src/Presentation/RealEstateApp.ClientApp
npm run lint; npm run build; npm run test
```
