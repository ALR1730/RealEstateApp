# Matriz de Trazabilidad Bidireccional QA ISTQB (`CTFL v4.0` + `CT-TAE`)

> Documento vivo de trazabilidad entre requisitos funcionales/no funcionales de **RealEstateApp**, técnicas de diseño de pruebas **ISTQB CTFL v4.0**, arquitectura **CT-TAE** (Page Object Model + Fixtures aislados), y evidencia automatizada con **Playwright** (`Desktop Chrome` + `Pixel 7`).

---

## 1. Arquitectura CT-TAE (Capa de Automatización)

| Capa CT-TAE | Implementación en `ClientApp/e2e/` | Responsabilidad |
|---|---|---|
| **Configuración y Reportes** | `playwright.config.ts` | Proyectos `chromium-desktop` (`Desktop Chrome`) y `chromium-mobile` (`Pixel 7`). Reporters `list`, `html`, `junit` (`test-results/junit-istqb.xml`) y `json` (`test-results/results-istqb.json`). |
| **Fixtures & Guardrails** | `e2e/fixtures/testFixtures.ts` | Inyección de Page Objects (`homePage`, `loginPage`, `catalogPage`, `simulatorPage`) y auto-fixture `guardPageErrors` (`pageerror === []` obligatorio en cada caso). |
| **Stubs / Mocks de API** | `e2e/fixtures/apiMocks.ts` | `installDefaultPublicApiMocks(page, options?)` desacopla rutas `/api/v1/**` y aborta SignalR (`/hubs/**`) en modo local (`!PLAYWRIGHT_BASE_URL`) manteniendo compatibilidad con entornos desplegados (Render). |
| **Page Object Models (POM)** | `e2e/pages/*.pom.ts` | `HomePage.pom.ts`, `LoginPage.pom.ts`, `CatalogPage.pom.ts`, `SimulatorPage.pom.ts` con selectores accesibles (`getByRole`, `getByPlaceholder`, `getByText`). |

---

## 2. Matriz de Trazabilidad Bidireccional (RTM)

| ID Caso (`TC-*`) | Requisito / Regla de Negocio | Técnica ISTQB (`CTFL v4.0`) | Archivo Spec | Tags | Viewports | Riesgo |
|---|---|---|---|---|---|---|
| **TC-SMK-001** | **REQ-PUB-01**: Carga inicial de Home (`/`) sin excepciones JS no capturadas y hero visible | Smoke / Sanity Testing | `e2e/smoke.spec.ts` | `@smoke` | Desktop Chrome, Pixel 7 | Crítico |
| **TC-SMK-002** | **REQ-AUTH-01**: Renderizado de `/login` y autocompletado rápido de credenciales demo (`client@realestate.com`) | Smoke / Sanity Testing | `e2e/smoke.spec.ts` | `@smoke` | Desktop Chrome, Pixel 7 | Crítico |
| **TC-SMK-003** | **REQ-SIM-01**: Renderizado del simulador hipotecario en `RD$` y recálculo rápido con inicial `30%` | Smoke / Sanity Testing | `e2e/smoke.spec.ts` | `@smoke` | Desktop Chrome, Pixel 7 | Alto |
| **TC-EP-001** | **REQ-SIM-02**: Partición válida por defecto (`RD$ 5,500,000`, `20%` inicial) muestra cuota fija en `RD$` sin `NaN`/`Infinity` | Partición de Equivalencia (EP) | `e2e/simulator.istqb.spec.ts` | `@regression`, `@ep`, `@bva` | Desktop Chrome, Pixel 7 | Alto |
| **TC-EP-002** | **REQ-SIM-03**: Partición inválida en precio negativo (`-1000`) saneada (`>= 0`) sin `NaN` ni excepción | Partición de Equivalencia (EP) | `e2e/simulator.istqb.spec.ts` | `@regression`, `@ep`, `@bva` | Desktop Chrome, Pixel 7 | Medio |
| **TC-BVA-001** | **REQ-SIM-04**: Precio en frontera mínima (`500,000 RD$`) produce cuota válida en `RD$` sin `NaN` | Análisis de Valores Límite (BVA) | `e2e/simulator.istqb.spec.ts` | `@regression`, `@ep`, `@bva` | Desktop Chrome, Pixel 7 | Medio |
| **TC-BVA-002** | **REQ-SIM-05**: Precio en frontera máxima (`50,000,000 RD$`) produce cuota válida en `RD$` sin desbordamiento ni `NaN` | Análisis de Valores Límite (BVA) | `e2e/simulator.istqb.spec.ts` | `@regression`, `@ep`, `@bva` | Desktop Chrome, Pixel 7 | Medio |
| **TC-BVA-003** | **REQ-SIM-06**: Inicial en fronteras (`10%`, `20%`, `30%`, `40%`, `80%`) actualiza etiqueta `Inicial (X%)` y `%` a financiar (`100 - X%`) | Análisis de Valores Límite (BVA) | `e2e/simulator.istqb.spec.ts` | `@regression`, `@ep`, `@bva` | Desktop Chrome, Pixel 7 | Medio |
| **TC-BVA-004** | **REQ-SIM-07**: Despliegue de tabla de amortización paginada por año (`Año 1 de 20` → `Año 2 de 20`, `12` cuotas/año = `240` cuotas totales) sin valores corruptos | Análisis de Valores Límite (BVA) | `e2e/simulator.istqb.spec.ts` | `@regression`, `@ep`, `@bva` | Desktop Chrome, Pixel 7 | Medio |
| **TC-DT-001** | **REQ-RBAC-01**: Usuario `Anónimo` intentando acceder a `/client` o `/admin` es redirigido a `/login` | Tabla de Decisión (Decision Table) | `e2e/auth-rbac.istqb.spec.ts` | `@regression`, `@decision-table`, `@security` | Desktop Chrome, Pixel 7 | Crítico |
| **TC-DT-002** | **REQ-RBAC-02**: Rol `Client` autenticado accede a `/client` (`Búsqueda & Favoritos`) | Tabla de Decisión (Decision Table) | `e2e/auth-rbac.istqb.spec.ts` | `@regression`, `@decision-table`, `@security` | Desktop Chrome, Pixel 7 | Crítico |
| **TC-DT-003** | **REQ-RBAC-03**: Rol `Client` es denegado en `/agent` y `/admin` redirigiendo a `/` | Tabla de Decisión (Decision Table) | `e2e/auth-rbac.istqb.spec.ts` | `@regression`, `@decision-table`, `@security` | Desktop Chrome, Pixel 7 | Crítico |
| **TC-DT-004** | **REQ-RBAC-04**: Rol `Agent` accede a `/agent` (`Panel de Agente Inmobiliario`) y es denegado en `/admin` redirigiendo a `/` | Tabla de Decisión (Decision Table) | `e2e/auth-rbac.istqb.spec.ts` | `@regression`, `@decision-table`, `@security` | Desktop Chrome, Pixel 7 | Crítico |
| **TC-DT-005** | **REQ-RBAC-05**: Rol `Admin` accede a `/admin` (`Dashboard de KPIs y Control Global`) | Tabla de Decisión (Decision Table) | `e2e/auth-rbac.istqb.spec.ts` | `@regression`, `@decision-table`, `@security` | Desktop Chrome, Pixel 7 | Crítico |
| **TC-ST-001** | **REQ-SES-01**: Transición fallida `Anónimo → Login Inválido` (`HTTP 400`) muestra error y retiene en `/login` | Transición de Estados (State Transition) | `e2e/session-states.istqb.spec.ts` | `@regression`, `@state-transition`, `@security` | Desktop Chrome, Pixel 7 | Crítico |
| **TC-ST-002** | **REQ-SES-02**: Transición `Anónimo → Autenticado` redirige a `/client` sin almacenar JWT/tokens en `localStorage` ni `sessionStorage` | Transición de Estados + Seguridad | `e2e/session-states.istqb.spec.ts` | `@regression`, `@state-transition`, `@security` | Desktop Chrome, Pixel 7 | Crítico |
| **TC-ST-003** | **REQ-SES-03**: Persistencia `Autenticado → Recarga (F5)` restaura sesión silenciosamente vía `POST /api/v1/account/refresh` en `/client` | Transición de Estados (State Transition) | `e2e/session-states.istqb.spec.ts` | `@regression`, `@state-transition`, `@security` | Desktop Chrome, Pixel 7 | Alto |
| **TC-ST-004** | **REQ-SES-04**: Transición `Autenticado → Logout` ejecuta `POST /api/v1/account/revoke` y bloquea acceso posterior a `/client` hacia `/login` | Transición de Estados (State Transition) | `e2e/session-states.istqb.spec.ts` | `@regression`, `@state-transition`, `@security` | Desktop Chrome, Pixel 7 | Crítico |
| **TC-EG-001** | **REQ-CAT-01**: Ruta heredada `/properties` redirige a `/catalog` y los enlaces de detalle exponen `UUID` (`/property/<uuid>`) evitando IDs secuenciales (IDOR) | Partición de Equivalencia + Seguridad | `e2e/catalog-resilience.istqb.spec.ts` | `@regression`, `@ep`, `@error-guessing` | Desktop Chrome, Pixel 7 | Alto |
| **TC-EG-002** | **REQ-CAT-02**: Catálogo vacío (`items: []`, `totalCount: 0`) renderiza estado limpio sin tarjetas rotas ni `pageerror` | Predicción de Errores (Error Guessing) | `e2e/catalog-resilience.istqb.spec.ts` | `@regression`, `@ep`, `@error-guessing` | Desktop Chrome, Pixel 7 | Medio |
| **TC-EG-003** | **REQ-CAT-03**: Fallo `HTTP 500` en `GET /api/v1/properties` mantiene estabilidad de interfaz sin crash ni `pageerror` | Predicción de Errores (Error Guessing) | `e2e/catalog-resilience.istqb.spec.ts` | `@regression`, `@ep`, `@error-guessing` | Desktop Chrome, Pixel 7 | Alto |
| **TC-EG-004** | **REQ-NAV-404**: Ruta inexistente (`/ruta-inexistente-istqb-404`) muestra pantalla `404` (`Página No Encontrada`) con enlace funcional `Ir al Inicio` (`/`) | Predicción de Errores (Error Guessing) | `e2e/catalog-resilience.istqb.spec.ts` | `@regression`, `@ep`, `@error-guessing` | Desktop Chrome, Pixel 7 | Medio |

---

## 3. Cobertura y Resumen por Suite

- **Total de casos únicos (`TC-*`)**: **22** casos distribuidos en **5 suites** (`smoke`, `simulator.istqb`, `auth-rbac.istqb`, `session-states.istqb`, `catalog-resilience.istqb`).
- **Ejecución multi-viewport**: **44 ejecuciones totales** (`22` en `chromium-desktop` + `22` en `chromium-mobile` Pixel 7).
- **Cobertura de técnicas ISTQB**:
  - **Smoke Testing**: 3 casos (`TC-SMK-001..003`)
  - **Partición de Equivalencia (EP)**: 3 casos (`TC-EP-001..002`, `TC-EG-001`)
  - **Análisis de Valores Límite (BVA)**: 4 casos (`TC-BVA-001..004`)
  - **Tablas de Decisión (RBAC)**: 5 casos (`TC-DT-001..005`)
  - **Transición de Estados (Ciclo de Sesión)**: 4 casos (`TC-ST-001..004`)
  - **Predicción de Errores (Error Guessing)**: 3 casos (`TC-EG-002..004`)

---

## 4. Comandos de Ejecución

Desde `src/Presentation/RealEstateApp.ClientApp/`:

```bash
# Suite completa (Desktop Chrome + Pixel 7) + generación de junit-istqb.xml y results-istqb.json
npm run test:e2e

# Solo pruebas de humo (@smoke) — compatible local y Render
npm run test:e2e:smoke

# Solo suite de regresión (@regression)
npm run test:e2e:regression

# Solo pruebas de seguridad, RBAC y ciclo de sesión (@security)
npm run test:e2e:security

# Modo visual / depuración
npm run test:e2e:headed
npm run test:e2e:ui
```

### Ejecución contra Entorno Desplegado (Render / Staging)

```powershell
$env:PLAYWRIGHT_BASE_URL="https://realestateapp-client.onrender.com"
npm run test:e2e:smoke
```

> **Nota:** Las suites `@decision-table`, `@state-transition` y `@error-guessing` omiten su ejecución automáticamente mediante `test.skip(!!process.env.PLAYWRIGHT_BASE_URL, ...)` cuando se apunta a un entorno remoto para evitar efectos secundarios sobre datos productivos y asegurar determinismo en los mocks locales.
