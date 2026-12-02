# Plan ALPHA — Corrección de Brechas Funcionales, Seguridad y Cumplimiento (`PR #6`)

> **Rama:** `fix/cumplimiento-funcional-y-seguridad`
> **Responsable:** Angel Luis Rosario (ALR COMPANY)
> **Base:** `main` (`1ad807c`)

---

## 1. Alcance y Capas Afectadas

- **Presentation (`WebApi`):**
  - `LeadsController.cs`: autorización de propiedad (`lead.AgentId == currentUserId`) en `GetById`, `Update`, `MoveToStage`, `UpdateSortOrder` y `Delete` (mitigación IDOR).
  - `DocumentsController.cs`: reemplazar `Forbid(ex.Message)` (HTTP 500) por respuesta JSON `403 Forbidden`.
  - `OffersController.cs`: habilitar `[Authorize(Roles = "Agent,Owner")]` en `received`, `accept`, `reject` y `counter-offer`.
  - `AccountController.cs`: resolver origen frontend (`FRONTEND_URL` > `Request.Scheme://Request.Host`) para enlaces de confirmación de correo y reset password.
- **Infrastructure (`Persistence` + `Shared`):**
  - `AccountService.cs`: lanzar `ValidationException` en fallos de `ResetPasswordAsync` (en lugar de devolver strings de error bajo HTTP 200).
  - `EmailService.cs`: habilitar `IsBodyHtml = true` y envío asíncrono `SendMailAsync`.
  - `DefaultRealEstateData.cs`: poblar `PriceInDOP` en las 4 propiedades semilla (habilitando comparables AVM reales) y retirar el placeholder `VideoUrl` de Rickroll.
- **Core (`Application`):**
  - `PropertyValuationService.cs`: corregir signo invertido en clasificación (`> +10%` => `"Subvalorada"`, `< -10%` => `"Sobrevalorada"`).
  - `PropertyService.cs`: validar cuota de destacados (`CanAgentFeaturePropertyAsync`) también al activar `IsFeatured` mediante `Update`.
  - `SavedSearchService.cs`: alinear enlace de alerta por correo a `/property/{id}` con base `FRONTEND_URL`.
- **Presentation (`ClientApp` React 18 SPA):**
  - `CurrencyContext.tsx`: leer `data?.exchangeRate ?? data?.rate`.
  - `ResetPasswordPage.tsx`: enviar `newPassword` acorde al DTO backend y mostrar error vía `getApiErrorMessage`.
  - `RegisterAgentPage.tsx`: redirigir tras registro a `/pending-activation`.
  - `MyPropertiesPage.tsx`: añadir acciones de **Destacar** y **Editar** inmueble.
  - `AgentsPage.tsx`: añadir enlace al detalle del agente `/agent-details/:id`.
  - `vite.config.ts`: agregar proxy `/uploads` hacia `http://localhost:5196`.
- **Tests (`UnitTests` + `Vitest`) & Docs:**
  - Nuevas pruebas xUnit (`ComplianceAndSecurityFixesTests.cs`, `PropertyValuationServiceTests.cs`, `PropertyServiceTests.cs`) y Vitest (`CurrencyContext.test.tsx`).
  - Sincronización de `docs/FICHA_TECNICA.md` y `docs/ROADMAP.md`.

---

## 2. Criterios de Aceptación (`GIVEN / WHEN / THEN`)

1. **IDOR mitigado en Leads:** *GIVEN* un lead perteneciente al agente A *WHEN* el agente B invoca `GET/PUT/PATCH/DELETE /api/v1/leads/{id}` *THEN* el controlador responde `403 Forbid` sin mutar datos.
2. **Permisos en Documentos y Ofertas Owner:** *GIVEN* `ValidationException` por falta de propiedad en `DocumentsController` *WHEN* se solicita listado o borrado *THEN* devuelve HTTP `403` JSON; *GIVEN* un `Owner` *WHEN* consulta/gestiona `/api/v1/offers/received|accept|reject|counter-offer` *THEN* `[Authorize]` incluye `Agent,Owner`.
3. **Reset Password y Enlaces Email reales:** *GIVEN* contraseñas distintas o token inválido en `ResetPasswordAsync` *WHEN* se envía `POST /api/v1/account/reset-password` con `newPassword` *THEN* falla con `ValidationException` (HTTP `400` RFC 7807) y nunca retorna éxito falso `200`; *WHEN* existe `FRONTEND_URL` *THEN* los enlaces apuntan al frontend SPA.
4. **AVM y Cuota de Destacados:** *GIVEN* una propiedad con valor estimado >10% sobre su precio actual *WHEN* se ejecuta `CalculateValuationAsync` *THEN* clasifica como `"Subvalorada"` (y viceversa `"Sobrevalorada"`); *WHEN* `Update` intenta activar `IsFeatured` sin cuota *THEN* lanza `ValidationException`.
5. **Tasa en vivo `CurrencyContext` y navegación SPA:** *GIVEN* `{ exchangeRate: 61.25 }` desde `/api/v1/currency/rates` *WHEN* monta `CurrencyProvider` *THEN* `exchangeRate` adopta `61.25`.

---

## 3. Riesgos y Guardarraíles

- **Migraciones de BD:** Ninguna (`0` cambios de esquema).
- **Impacto en producción:** Seguro y retrocompatible; corrige bugs de contrato, autorización y UX.
- **Rollback:** `git revert` del merge commit en `main`.
