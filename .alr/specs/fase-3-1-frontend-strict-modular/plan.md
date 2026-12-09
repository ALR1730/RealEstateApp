# Contrato ALPHA — Sub-PR 3.1: Frontend Estricto, Logger, SignalR, API/i18n y Descomposición SRP

> **Rama:** `refactor/fase-3-1-frontend-strict-modular`  
> **Base:** `main` (`4a157affd4e86fc3a5e916f871389a05bc640689`)  
> **Migraciones de BD:** **Ninguna** (`0` cambios en backend/esquema)  
> **Protocolos:** `ALPHA` · `GAMMA` · `DELTA` · `ZETA` · `alr-qa-tdd` · `impeccable`

---

## 1. Alcance y Archivos Afectados (`ClientApp`)

1. **TypeScript Estricto (`strict: true`):**
   - `src/Presentation/RealEstateApp.ClientApp/tsconfig.json`: activar `"strict": true`, `"noUnusedLocals": true`, `"noUnusedParameters": true`.
   - Corregir los 14 diagnósticos en `main.tsx`, `ErrorBoundary.tsx`, `AdminDashboard.tsx`, `AgentDashboard.tsx`, `ManageAgentsPage.tsx`, `ManageUsersPage.tsx`, `BuyAbilityPage.tsx`, `AuthContext.test.tsx`, `BuyAbilityPage.test.tsx`, `EmbedSecurity.test.tsx`, `ErrorBoundary.test.tsx`.
2. **Observabilidad Cliente (`0` `console.*` en producción):**
   - Crear `src/utils/logger.ts` + `src/tests/logger.test.ts`.
   - Reemplazar las `134` llamadas `console.*` en `src/` por `logger.*`.
   - Activar `'no-console': 'error'` en `eslint.config.js` (eximiendo `src/utils/logger.ts` y `src/tests/**`).
3. **SignalR StrictMode Cleanup & UUID:**
   - `src/context/NotificationContext.tsx` + `src/tests/NotificationContext.test.tsx`.
4. **Modularización API & i18n:**
   - Dividir `src/api/services.ts` en `helpers.ts`, `adapters.ts`, `auth.api.ts`, `properties.api.ts`, `offers.api.ts`, `appointments.api.ts`, `admin.api.ts`, `subscriptions.api.ts`, `aiSearch.api.ts` + barrel `services.ts`.
   - Extraer diccionarios de `src/context/LanguageContext.tsx` hacia `src/i18n/es.json` y `src/i18n/en.json` (carga lazy bajo demanda) y actualizar `src/tests/LanguageContext.test.tsx`.
5. **Descomposición SRP (`<= 250` líneas):**
   - Extraer subcomponentes cohesivos sin alterar copy, diseño ni locators accesibles para `CreateEditPropertyPage.tsx`, `CreateOwnerPropertyPage.tsx`, `ManageSubscriptionsPage.tsx`, `PropertiesCatalogPage.tsx`, `PropertyDetailPage.tsx` y `BuyAbilityPage.tsx`.

---

## 2. Criterios de Aceptación (`GIVEN / WHEN / THEN`)

1. **GIVEN** `"strict": true`, `"noUnusedLocals": true`, `"noUnusedParameters": true` y `'no-console': 'error'`,
   **WHEN** se ejecutan `npm run lint`, `npm run build` y `npm run test`,
   **THEN** finalizan con exit `0`, **`0` errores**, **`0` warnings ESLint**, **`0` `any`** y **`0` `console.*`** fuera de `logger.ts` y `tests/`.
2. **GIVEN** las 6 páginas refactorizadas y `LanguageContext.tsx`,
   **WHEN** se miden líneas y se ejecuta `npm run test:e2e` (Playwright ISTQB Desktop + Mobile vía `alr-qa-tdd`),
   **THEN** todas las páginas extraídas y nuevos subcomponentes tienen `<= 250` líneas, `LanguageContext.tsx < 110` líneas, Vite genera un chunk lazy separado para `en-*.js`, y pasan los **`44/44`** tests E2E.
