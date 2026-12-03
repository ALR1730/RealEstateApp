# Roadmap de Evolución Técnica — RealEstateApp

Este roadmap refleja exactamente el estado verificado en el repositorio y está sincronizado con los contratos de ingeniería en [`.alr/specs/turing-upgrade/plan.md`](../.alr/specs/turing-upgrade/plan.md).

---

## Fase 0: Contención de Seguridad P0 — ✅ Completada (`PR #2`, `8c8f519`)
- [x] Mitigación BOLA/IDOR en `ChatsController` / `PropertiesController` y autorización en hubs SignalR (`ChatHub`, `NotificationHub`).
- [x] Triple Barrera de validación de archivos (tamaño, extensión/MIME y magic bytes) + protección path-traversal en `FileStorageService`.
- [x] Protección contra DoS financiero en `FinancingService` y anti-XSS `sandbox` en embeds de video/tours 360°.
- [x] Retiro de secretos hardcodeados en `appsettings.json` y restricción CORS en producción.

---

## Fase 1: Integridad Arquitectónica, Concurrencia y Neon PostgreSQL — ✅ Completada (`PR #3` y `PR #4`)
- [x] **Fase 1A (`0b911a3`):** Patrón `Result<T>` y respuestas de error estandarizadas RFC 7807 (`ProblemDetails`), eliminación de dependencias ASP.NET Core en `Core.Application`, métodos ricos de dominio y atomicidad transaccional mediante `IUnitOfWork.ExecuteTransactionAsync`.
- [x] **Fase 1B (`a9c6cf1`):**
  - Tokens de concurrencia optimista (`RowVersion`) en `Property` y `Offer` con migración `AddConcurrencyRowVersion`.
  - Paginación obligatoria `PagedResult<T>` en backend y catálogo SPA.
  - Refactorización modular de `AiSearchService` en extractores independientes + caché.
  - Modularización de `ApplicationDbContext` en 24 `IEntityTypeConfiguration<T>` y paridad SQL Server / Neon PostgreSQL (`DatabaseConnectionResolver` + `PostgresConnectionStringParser`).
  - CI/CD automatizado en GitHub Actions con despliegue vía Deploy Hooks hacia Render + Neon PostgreSQL (`496` xUnit + `126` Vitest).

---

## Saneamiento Documental y Brechas Funcionales — ✅ Completada (`PR #5` y `PR #6`)
- [x] **PR #5 (`1ad807c`):** Limpieza de binarios y proyectos heredados muertos (`WebApp/`, proyectos mock MCP), eliminación de archivos históricos con secretos expuestos, endurecimiento de `.gitignore` y consolidación documental en `docs/`.
- [x] **PR #6 (`fix/cumplimiento-funcional-y-seguridad`):** Resueltos los desajustes auditados entre documentación y código (`LeadsController` IDOR, `ResetPassword` payload `newPassword` + HTTP `400` + enlace `FRONTEND_URL`, `EmailService` HTML async, `CurrencyContext` `exchangeRate`, ofertas para rol `Owner`, `DocumentsController` `403` JSON, signo AVM + `PriceInDOP` en seeds, cuota destacados en `Update`, botones editar/destacar en agente, enlaces en `AgentsPage` y proxy `/uploads` en Vite), respaldados con `507` ejecuciones xUnit + `127` tests Vitest.

---

## Fase 2: Auth Moderna, Pagos Reales y Observabilidad — ✅ Completada (`PR #9` – `PR #13`)
- [x] **PR #9 (`c7efaa6`):** Logging estructurado Serilog JSON (`CorrelationId`, `UserId`, `RequestPath`), eliminación de `Console.*` en `src/`, health checks (`/health/live`, `/health/ready` con `AddDbContextCheck`), `Dockerfile` no-root (`USER app`, UID `1654`, `HEALTHCHECK`) y endurecimiento CI/CD (`dotnet format analyzers`, `npm ci`, smoke Docker).
- [x] **PR #10 (`d8c3ce2`):** JWT de corta duración (`15 min`) + Refresh Token Rotation (`RT1 -> RT2`, SHA-256) en cookies `HttpOnly` con revocación de familia por reutilización (`AddRefreshTokens`), revocación en logout (`/api/v1/account/revoke`) y almacenamiento del Access Token únicamente en memoria React.
- [x] **PR #11 (`2cd9ca2`):** Pasarela de pagos con guarda de producción (`PaymentService`), `Idempotency-Key` persistente (`AddIdempotencyKeys`) en `POST /api/v1/subscriptions/upgrade` y webhooks firmados HMAC con comparación en tiempo constante (`POST /api/v1/webhooks/{provider}`).
- [x] **PR #12 (`f14bd9a`):** Almacenamiento stateless en nube compatible con S3 / Cloudflare R2 (`CloudFileStorageService` con AWS SigV4 sin SDK adicional), archivos privados (`property-documents` / `verifications`) y URLs prefirmadas temporales (`TTL <= 15 min`).
- [x] **PR #13 (`feat/fase-2-2-public-ids-uuidv7`):** Public IDs opacos (`UUIDv7` vía `IHasPublicId` y `Guid.CreateVersion7()`) con migración `AddPublicIds`, sincronización idempotente Neon PostgreSQL (`PostgresSchemaSynchronizer`), `IPublicIdResolver`, ocultación de claves primarias enteras en respuestas JSON/URLs públicas REST y migración integral en `ClientApp`.

---

## Fase 3: Frontend Estricto, TDD Social y Cobertura — ⏳ Pendiente
- [ ] TypeScript `"strict": true`, cero `any`, cero warnings ESLint y cero `console.*` en producción.
- [ ] Modularización de traducciones i18n fuera de `LanguageContext.tsx` y eliminación completa de `ViewModels/` heredados en `Core.Application`.
- [ ] Pruebas sociales Anti-Mockitis (`>= 95%` cobertura en reglas críticas de negocio), cobertura completa de los 25 controladores y suite E2E con Playwright.
