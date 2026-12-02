# Ficha Técnica Oficial — RealEstateApp V2

> **Organización:** ALR COMPANY — División de Ingeniería de Software
> **Líder & Fundador:** Angel Luis Rosario ([github.com/ALR1730](https://github.com/ALR1730))
> **Mentor & Base Formativa:** Ing. Leonardo (Programación III, Clean Onion Architecture & .NET)
> **Estado de referencia:** Rama `main` (`a9c6cf1`) — Post Fase 0, Fase 1A y Fase 1B

---

## 1. Identificación del Sistema

| Parámetro | Detalle |
| :--- | :--- |
| **Nombre** | **RealEstateApp** |
| **Repositorio** | `ALR1730/RealEstateApp` |
| **Arquitectura** | Backend REST API (`.NET 10`, Clean Onion Architecture) + Frontend SPA (`React 18`, TypeScript, Vite) |
| **Persistencia** | Dual **Neon PostgreSQL (`Npgsql 10.0.3`)** / **Microsoft SQL Server** + **EF Core InMemory** (desarrollo y pruebas) |
| **Moneda y Localización** | Peso Dominicano (`DOP / RD$`) con conversión visual `DOP ↔ USD`; cultura `es-DO` |

---

## 2. Stack Tecnológico Verificado

### 2.1 Backend (`.NET 10.0`)
- **Runtime y Web:** `.NET 10.0`, ASP.NET Core Web API (`Microsoft.NET.Sdk.Web`), Nullability e Implicit Usings habilitados.
- **ORM y Proveedores (`RealEstateApp.Infrastructure.Persistence`):**
  - `Microsoft.EntityFrameworkCore.SqlServer` `10.0.10` + `Microsoft.EntityFrameworkCore.SqlServer.NetTopologySuite` `10.0.10` (`NetTopologySuite 2.6.0`)
  - `Npgsql.EntityFrameworkCore.PostgreSQL` `10.0.3`
  - `Microsoft.EntityFrameworkCore.InMemory` `10.0.10`
  - `DatabaseConnectionResolver` + `PostgresConnectionStringParser` (soporte `DATABASE_URL` para Neon con `sslmode` y `channel_binding`)
- **Identidad y Seguridad:**
  - `Microsoft.AspNetCore.Identity.EntityFrameworkCore` `10.0.10` (usando `IdentityUser` e `IdentityRole`)
  - `Microsoft.AspNetCore.Authentication.JwtBearer` `10.0.10` (JWT Bearer stateless de 60 min; sin `Key` hardcodeada en producción)
  - Control de acceso por roles (`Admin`, `Agent`, `Client`, `Developer`, `Owner`) y rate limiting (`AuthPolicy`, `PublicComputePolicy`)
- **Aplicación y Mapeo:** `Core.Application` sin dependencias ASP.NET Core; `AutoMapper 16.2.0`; patrón `Result<T>` y manejo global de excepciones RFC 7807 (`GlobalExceptionMiddleware` + `ApiGlobalExceptionFilter`).
- **Tiempo Real y Documentación API:** SignalR (`ChatHub`, `NotificationHub`) y Swagger/OpenAPI (`Swashbuckle.AspNetCore 7.0.0`).

### 2.2 Frontend (`RealEstateApp.ClientApp`)
- **Core:** React `18.3.1`, TypeScript `5.7.2`, Vite `6.4.3`.
- **UI y Estilos:** Tailwind CSS `3.4.16` (`darkMode: 'class'`), PostCSS `8.4.49`, Lucide React `0.468.0`, Context API (`AuthContext`, `CurrencyContext`, `ThemeContext`, `NotificationContext`, `CompareContext`, `LanguageContext`).
- **Enrutamiento y Red:** React Router DOM `6.28.0`, Axios `1.7.9`, `@microsoft/signalr 8.0.7`.
- **Mapas, Gráficos y Calendario:** Leaflet `1.9.4` + React-Leaflet `4.2.1` (OpenStreetMap), Recharts `3.10.1`, FullCalendar `6.1.21` (`@fullcalendar/react`, `daygrid`, `timegrid`, `interaction`).

### 2.3 Aseguramiento de Calidad (QA)
- **Backend:** xUnit `2.9.2` + Moq `4.20.72` + FluentAssertions `6.12.2` + Coverlet `6.0.2` — **54 archivos de test** (`507` ejecuciones en CI verde).
- **Frontend:** Vitest `4.1.11` + React Testing Library `16.1.0` + `@testing-library/jest-dom 6.6.3` — **13 suites** (`127` tests en CI verde).

---

## 3. Arquitectura por Capas (Clean Onion)

1. **`RealEstateApp.Core.Domain`:** Cero dependencias externas. Contiene **26 entidades** de negocio, invariantes de dominio, enumeraciones, excepciones y `IHasConcurrencyToken` (`RowVersion`).
2. **`RealEstateApp.Core.Application`:** **25 servicios** de aplicación + **12 módulos** bajo `Services/AiSearch/`, DTOs (`Request`/`Response`), configuraciones y validadores financieros (cálculo francés de amortización y BuyAbility). *(Aún conserva ViewModels heredados pendientes de migración total a DTOs en Fase 3).*
3. **`RealEstateApp.Infrastructure.Persistence`:** `ApplicationDbContext` modularizado en **24 archivos `IEntityTypeConfiguration<T>`**, `UnitOfWork` con `ExecuteTransactionAsync`, repositorios especializados, migraciones SQL Server (`AddConcurrencyRowVersion`) y sembradores (`Seeds/`).
4. **`RealEstateApp.Infrastructure.Shared`:** `FileStorageService` (disco local con protección anti path-traversal), `EmailService` (SMTP opcional), `PaymentService` (simulador actual) y `WhatsAppService`.
5. **`RealEstateApp.Presentation.WebApi`:** **25 controladores** REST versionados (`/api/v1/*`) + `ChatHub` + `NotificationHub`.
6. **`RealEstateApp.ClientApp`:** **57 páginas React** organizadas por rol (`admin/`, `agent/`, `auth/`, `client/`, `developer/`, `owner/`, `public/`) + PWA (`manifest.json`, `sw.js`, `offline.html`).

---

## 4. Roles, Reglas de Negocio e Invariantes

### Roles del Sistema (`DefaultRoles.cs`)
| Rol | Capacidades Principales Verificadas |
| :--- | :--- |
| `Admin` | Dashboard KPIs, gestión y reasignación de agentes, aprobación KYC, administración de usuarios/admins/developers, liquidación de comisiones, gestión de propiedades y catálogos. |
| `Agent` | Publicación de propiedades (límite según plan de suscripción), recepción de ofertas/contraofertas con cierre atómico, citas, chat SignalR, pipeline Kanban CRM, avalúos AVM, documentos, verificación KYC y comisiones. |
| `Client` | Catálogo paginado (`PagedResult<T>`), favoritos, búsquedas guardadas, envío de ofertas, agendamiento de citas, chat SignalR, simulador hipotecario, evaluación BuyAbility y reseñas post-transacción. |
| `Owner` | Portal propio para publicar inmuebles propios con límite estricto de **2 propiedades** (`PropertyLimits.MaxOwnerProperties = 2`). |
| `Developer` | Portal técnico con referencia de endpoints API y CRUD de catálogos (`PropertyTypes`, `SaleTypes`, `Improvements`). |

### Invariantes Críticas
1. **Cierre Atómico de Oferta:** `OfferService` ejecuta aceptación de oferta o contraoferta, transición de `Property` a vendida, rechazo en cascada de ofertas pendientes competidoras y registro automático de `Commission` dentro de `IUnitOfWork.ExecuteTransactionAsync(...)`, protegido además por token de concurrencia optimista (`RowVersion`).
2. **Paginación Estricta:** `GET /api/v1/properties` retorna `PagedResult<PropertyDto>` con tamaño de página por defecto `20` y máximo `50`.
3. **Triple Barrera en Uploads:** `FileValidationService` valida tamaño (`<= 10 MB` imágenes/documentos; `<= 5 MB` KYC), lista blanca de extensiones/MIME y firma binaria (magic bytes).
4. **Simulador Hipotecario Francés (`RD$`):** Implementado en `FinancingService` (`SimulatorController`) con protección contra parámetros inválidos (`termInYears`, tasa y enganche).
5. **Códigos de Propiedad:** `PropertyCodeGenerator` genera códigos únicos de **9 caracteres** (prefijo de 3 letras + 6 caracteres hexadecimales); las propiedades semilla utilizan códigos cortos de 6 caracteres (`APT101`, `VIL202`, `CAS303`, `PNT404`).

---

## 5. Catálogo de Controladores API (`/api/v1/...`) y Hubs

- **Controladores REST (25):** `Account`, `Admin`, `Agents`, `AiSearch`, `Appointments`, `BuyAbility`, `Chats`, `Commissions`, `Currency`, `Documents`, `Favorites`, `Improvements`, `Leads`, `Offers`, `Owners`, `Properties`, `PropertyTypes`, `Provinces`, `Reviews`, `SaleTypes`, `SavedSearches`, `Simulator`, `Subscriptions`, `Valuation`, `Verifications`.
- **SignalR Hubs (2):** `/hubs/chat` (activo en tiempo real con validación de acceso por hilo) y `/hubs/notifications` (registrado en WebApi).

---

## 6. Estado Honesto de Integraciones y Alcance Actual

Para evitar ambigüedades entre lo planificado en fases futuras y lo que ya corre en producción:

| Capacidad | Estado Real en `main` | Detalle / Próxima Fase |
| :--- | :--- | :--- |
| **Pagos y Suscripciones** | **Simulado** | `AgentSubscriptionPage` simula tarjeta CardNet/Azul y `SubscriptionsController` activa el plan directamente; `PaymentService` retorna transacciones simuladas. Pasarela real + `Idempotency-Key` → **Fase 2**. |
| **Búsqueda IA (`AiSearch`)** | **NLP por reglas** | Motor determinista modular (`7` extractores regex/palabras clave + caché `IMemoryCache`); no consume APIs externas de LLM. |
| **Correos (`SMTP`)** | **Condicional (No-Op sin config)** | `EmailService` envía vía `SmtpClient` solo si están configuradas las 5 claves `Smtp:Host/Port/Username/Password/From`; sin ellas omite el envío en silencio. |
| **Tokens JWT / Sesión** | **JWT Stateless (60 min)** | Sin Refresh Tokens ni revocación server-side en `Logout`. Rotation con cookies `HttpOnly` → **Fase 2**. |
| **Google OAuth** | **No implementado en WebApi/SPA** | Eliminado junto al legado MVC; no expuesto en `AccountController` ni `LoginPage`. |
| **`NotificationHub`** | **Registrado sin emisores push** | La mensajería instantánea productiva opera en `ChatHub`; los eventos push globales quedan pendientes de emisión desde backend. |
| **WhatsApp** | **Enlace externo `wa.me`** | Sin integración activa a Meta Cloud API (`WhatsAppService` sin inyección en flujos activos). |
| **Almacenamiento de Archivos** | **Disco local (`wwwroot/uploads`)** | En contenedores efímeros (Render Free) los archivos subidos no persisten entre reinicios. Migración a S3/R2 con URLs firmadas → **Fase 2**. |
| **Correcciones de cumplimiento funcional (PR #6)** | **Resuelto en código + TDD** | Corregidos IDOR en `LeadsController`, HTTP `403` JSON en `DocumentsController`, ofertas recibidas para `Owner`, `ResetPassword` (`newPassword` + error 400 + origen `FRONTEND_URL`), HTML async SMTP, tasa en vivo `CurrencyContext`, clasificación AVM + `PriceInDOP` semilla, validación de cuota en `Update`, acciones de edición/destacado en agente y proxy `/uploads`. |
