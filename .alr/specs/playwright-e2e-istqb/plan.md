# Spec ALPHA — Suite Playwright E2E bajo Estándar ISTQB (`CTFL v4.0` + `CT-TAE`)

## Arquitectura CT-TAE
- **Configuración (`playwright.config.ts`):**
  - Proyectos: `chromium-desktop` (`Desktop Chrome`) y `chromium-mobile` (`Pixel 7`).
  - Reporters: `list`, `html`, `junit` (`test-results/junit-istqb.xml`), `json` (`test-results/results-istqb.json`).
  - Evidencia: `trace: 'on-first-retry'`, `screenshot: 'only-on-failure'`, `video: 'retain-on-failure'`.
- **Page Objects (`e2e/pages/`):**
  - `HomePage.pom.ts`: `goto()`, `assertHeroVisible()`, `quickSearchButton()`, `propertyDetailLinks()`.
  - `LoginPage.pom.ts`: `goto()`, `fillCredentials(email, password)`, `clickDemoRole(emailRegex)`, `submit()`, `loginWith(email, password)`, `assertErrorVisible()`, `openUserMenuAndLogout(userPrefix)`.
  - `CatalogPage.pom.ts`: `goto(query?)`, `gotoLegacyPropertiesRoute()`, `assertCatalogHeadingVisible()`, `propertyLinks()`, `assertAllPropertyLinksUseUuid()`.
  - `SimulatorPage.pom.ts`: `goto()`, `priceInput()`, `selectDownPaymentPreset(percent)`, `setDownPaymentRange(percent)`, `toggleAmortizationTable()`, `assertDownPaymentLabel(percent)`, `assertNoNaNValues()`, `assertAmortizationTableVisible()`.
- **Fixtures (`e2e/fixtures/`):**
  - `apiMocks.ts`: `SAMPLE_PROPERTY_PUBLIC_ID_1`, `SAMPLE_PROPERTY_PUBLIC_ID_2`, `SAMPLE_PROPERTIES`, `installDefaultPublicApiMocks(page, options?)`.
  - `testFixtures.ts`: `homePage`, `loginPage`, `catalogPage`, `simulatorPage` + auto-fixture `guardPageErrors` (`pageerror === []`).

## Catálogo de Casos ISTQB (`TC-*`)

### Suite 1 — `@smoke` (`e2e/smoke.spec.ts`, Local + `PLAYWRIGHT_BASE_URL` Render)
- `TC-SMK-001`: Carga de página de inicio (`/`) sin errores no capturados y hero visible.
- `TC-SMK-002`: Renderizado de `/login` y autocompletado rápido de demostración (`client@realestate.com` / `Client123!`).
- `TC-SMK-003`: Renderizado del simulador hipotecario (`/simulator`) en `RD$` y cálculo al seleccionar inicial `30%`.

### Suite 2 — `@regression @ep @bva` (`e2e/simulator.istqb.spec.ts`)
- `TC-EP-001`: Partición válida por defecto (`RD$ 5,500,000`, `20%` inicial) muestra cuota fija en `RD$` y cero `NaN`.
- `TC-EP-002`: Partición inválida (entrada negativa `-1000` en precio) saneada a `0` sin `NaN` ni excepción.
- `TC-BVA-001`: Precio en límite inferior (`500000`) mantiene cálculos válidos sin `NaN`.
- `TC-BVA-002`: Precio en límite superior (`50000000`) mantiene cálculos válidos sin `NaN`.
- `TC-BVA-003`: Inicial en fronteras mínima (`10%`), presets (`20%`, `30%`, `40%`) y máxima (`80%` vía rango) actualiza etiqueta `Inicial (X%)` y porcentaje a financiar (`100 - X%`).
- `TC-BVA-004`: Despliegue de tabla completa de amortización muestra las 240 cuotas (`20 años * 12`) sin valores corruptos.

### Suite 3 — `@regression @decision-table @security` (`e2e/auth-rbac.istqb.spec.ts`, mocks locales cuando `!PLAYWRIGHT_BASE_URL`)
- `TC-DT-001`: Usuario `Anónimo` al acceder a `/client` o `/admin` → redirige a `/login`.
- `TC-DT-002`: Rol `Client` al acceder a `/client` → acceso concedido al portal de cliente.
- `TC-DT-003`: Rol `Client` al acceder a `/agent` o `/admin` → denegado y redirigido a `/`.
- `TC-DT-004`: Rol `Agent` → accede a `/agent`, denegado en `/admin` (redirige a `/`).
- `TC-DT-005`: Rol `Admin` → accede a `/admin`.

### Suite 4 — `@regression @state-transition @security` (`e2e/session-states.istqb.spec.ts`, mocks locales cuando `!PLAYWRIGHT_BASE_URL`)
- `TC-ST-001`: Transición inválida `Anónimo` → credenciales inválidas (`HTTP 400`) → permanece en `/login` mostrando mensaje de error.
- `TC-ST-002`: Transición válida `Anónimo` → `login` `Client` exitoso → redirige a `/client` y **cero** JWT/tokens en `localStorage` y `sessionStorage` (almacenamiento en memoria React).
- `TC-ST-003`: Persistencia `Autenticado` → recarga (`page.reload()`) → restaura sesión silenciosamente vía `POST /api/v1/account/refresh` permaneciendo en `/client`.
- `TC-ST-004`: Transición de salida `Autenticado` → clic en menú de usuario + `Cerrar Sesión` → ejecuta `POST /api/v1/account/revoke` y al navegar a `/client` redirige a `/login`.

### Suite 5 — `@regression @ep @error-guessing` (`e2e/catalog-resilience.istqb.spec.ts`, mocks locales cuando `!PLAYWRIGHT_BASE_URL`)
- `TC-EG-001`: Ruta heredada `/properties` redirige a `/catalog` y todos los enlaces de propiedades exponen `UUID` (`/property/<uuid>`) nunca enteros secuenciales.
- `TC-EG-002`: Estado vacío (`items: []`, `totalCount: 0`) muestra catálogo limpio sin tarjetas rotas ni `pageerror`.
- `TC-EG-003`: Resiliencia ante fallo `HTTP 500` de `/api/v1/properties` mantiene la UI estable sin `pageerror`.
- `TC-EG-004`: Ruta inexistente (`/ruta-inexistente-istqb-404`) renderiza página `404` ("Página No Encontrada") con enlace funcional `Ir al Inicio` (`/`).
