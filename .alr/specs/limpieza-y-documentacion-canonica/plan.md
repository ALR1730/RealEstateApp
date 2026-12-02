# Plan ALPHA — Limpieza del Repositorio y Documentación Canónica (`PR #5`)

> **Rama:** `chore/limpieza-y-documentacion-canonica`
> **Responsable:** Angel Luis Rosario (ALR COMPANY)
> **Base:** `main` (`a9c6cf1`)

---

## 1. Alcance y Capas Afectadas

- **Higiene / Seguridad (`DELTA`):**
  - Eliminar archivos históricos con credenciales/claves expuestas (`vulnerabilidades_y_defectos.md`, `technical_summary_phase_3.md`).
  - Eliminar carpetas muertas y binarios versionados (`src/Presentation/RealEstateApp.Presentation.WebApp/`, `context7/`, `sequential-thinking/`, `shadcn/`), 41 archivos dummy de `wwwroot/uploads/` y 5 reportes `scripts/dev/*-report.txt`.
  - Endurecer `.gitignore` para bloquear futuros uploads en `wwwroot/uploads/*` (manteniendo `.gitkeep`), reportes `scripts/dev/*-report.txt` y archivos `.env*`.
- **Documentación Canónica (Raíz + `docs/`):**
  - Mover los 2 PDFs de especificaciones originales a `docs/specs/`.
  - Eliminar los 24+ documentos históricos obsoletos de la era MVC y auditorías superadas (preservados en el historial Git).
  - Reescribir y consolidar documentación 100% veraz con el estado real de `main` (`a9c6cf1`):
    - Raíz: `README.md`, `AGENTS.md`
    - `docs/`: `FICHA_TECNICA.md`, `INSTALACION_Y_DESPLIEGUE.md`, `GUIA_DEMO_Y_PRUEBAS.md`, `PRESENTACION_EJECUTIVA.md`, `ROADMAP.md`
  - Actualizar `.alr/specs/turing-upgrade/plan.md` con el estado completado de Fase 0 y Fase 1.
- **Código de producción (`src/` y `tests/`):** **0 cambios** en este PR (los fixes de cumplimiento funcional van aislados en el PR #6).

---

## 2. Criterios de Aceptación (`GIVEN / WHEN / THEN`)

1. **Cero secretos expuestos en el árbol versionado:**
   - *GIVEN* el repositorio limpio en la rama `chore/limpieza-y-documentacion-canonica`
   - *WHEN* se ejecuta `git grep` buscando secretos históricos (`GOCSPX-`, `SuperSecretRealEstateAppJwtSigningKey`, `DefaultSecretKey1234567890`)
   - *THEN* todas las búsquedas devuelven 0 coincidencias.
2. **Eliminación de código muerto y residuos:**
   - *GIVEN* el árbol de directorios del repositorio
   - *WHEN* se listan la raíz, `src/Presentation/` y `wwwroot/uploads/`
   - *THEN* no existen `RealEstateApp.Presentation.WebApp/`, `context7/`, `sequential-thinking/`, `shadcn/`, reportes `*-report.txt` ni archivos dummy en `wwwroot/uploads/` (solo `.gitkeep`).
3. **Veracidad documental:**
   - *GIVEN* los documentos en `README.md`, `AGENTS.md` y `docs/*.md`
   - *WHEN* se contrastan contra el código en `main` (`a9c6cf1`) y los reportes de CI
   - *THEN* las versiones (.NET 10, React 18, EF Core 10, Npgsql 10), conteos (25 controladores, 57 páginas, 496 ejecuciones xUnit, 126 tests Vitest), credenciales seed y alcances de integraciones reflejan exactamente la realidad actual sin exageraciones.
4. **Cero impacto en compilación y tests:**
   - *GIVEN* `ClientApp` y la solución `.NET 10`
   - *WHEN* se ejecutan `npm run lint`, `npm run build`, `npm run test` y el pipeline CI en GitHub Actions
   - *THEN* el 100% de las validaciones pasan en verde.

---

## 3. Riesgos y Guardarraíles

- **Migraciones de BD:** Ninguna (`0` cambios en `Domain`/`Persistence`/`WebApi`).
- **Impacto en producción:** Nulo; únicamente documentación, limpieza de residuos y `.gitignore`.
- **Rollback:** `git revert` directo del squash commit en `main` si fuese necesario.
