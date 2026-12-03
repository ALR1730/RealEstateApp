# AGENTS.md — RealEstateApp

## Architecture

Clean Onion architecture:

- **`src/Presentation/RealEstateApp.ClientApp`** — React 18 SPA (Vite + TypeScript + Tailwind). Active frontend.
- **`src/Presentation/RealEstateApp.Presentation.WebApi`** — .NET 10 ASP.NET Core REST API. Backend with JWT Bearer & SignalR.
- **`src/Core/RealEstateApp.Core.Application`** — Business logic, DTOs, services.
- **`src/Core/RealEstateApp.Core.Domain`** — Domain entities.
- **`src/Infrastructure/RealEstateApp.Infrastructure.Persistence`** — EF Core 10 + PostgreSQL (Neon) / SQL Server / InMemory (`DatabaseConnectionResolver`).
- **`src/Infrastructure/RealEstateApp.Infrastructure.Shared`** — Shared infra services (culture, file storage).
- **`tests/RealEstateApp.UnitTests`** — xUnit + Moq + FluentAssertions.

**Important**: The solution file (`RealEstateApp.slnx`) does NOT include `ClientApp`. The React app is a standalone Node.js project.

## Commands

### Frontend (ClientApp)

All commands run from `src/Presentation/RealEstateApp.ClientApp/`:

```bash
npm run dev          # Vite dev server on port 5173
npm run build        # tsc + vite build
npm run test         # vitest run (single pass)
npm run test:watch   # vitest (watch mode)
npm run test:e2e     # playwright test (Chromium E2E in e2e/)
npm run lint         # eslint src/
npm run lint:fix     # eslint --fix
npm run format       # prettier --write
```

Verification order: `npm run lint` → `npm run build` → `npm run test`

### Backend (.NET)

From repo root:

```bash
dotnet build RealEstateApp.slnx
dotnet test RealEstateApp.slnx
```

## Environment

### Frontend

- `.env` at `ClientApp/.env` sets `VITE_API_URL` and `VITE_HUB_URL`
- Default API base: `http://localhost:5196/api/v1`
- Vite proxy forwards `/api`, `/hubs` (WebSocket), `/images` to `localhost:5196`

### Backend

- Database precedence (`DatabaseConnectionResolver`): `UseInMemoryDatabase=true` > `DATABASE_URL` > `DATABASE_URL_INTERNAL` > `ConnectionStrings:DefaultConnection`
- User Secrets for `JWTSettings:Key` (min 32 chars in Production), `DATABASE_URL` / `ConnectionStrings`, and optional `Smtp:*` (Google OAuth is not implemented in `WebApi`)
- WebApi runs on port 5196 (configured in `launchSettings.json`)

## Frontend Conventions

- **State management**: React Context API only (AuthContext, NotificationContext, CurrencyContext, ThemeContext, CompareContext). No Redux/Zustand.
- **Styling**: Tailwind CSS 3.4 utility classes. No component library (all custom components). `darkMode: 'class'` enabled.
- **Icons**: `lucide-react` exclusively.
- **HTTP**: Axios with JWT Bearer interceptor. All API calls go through `src/api/services.ts`.
- **Real-time**: SignalR (`@microsoft/signalr`) via `NotificationContext`.
- **Routing**: `react-router-dom` v6 with role-based `ProtectedRoute` guards.
- **Roles**: `Admin`, `Agent`, `Client`, `Developer`, `Owner` — checked via `useAuth().hasRole()`.
- **Currency**: All prices stored as DOP. `useCurrency()` converts for display.
- **Language**: UI is entirely in Spanish (es-DO locale, RD$ currency).

### File Organization

```
src/
  api/           — axiosClient.ts + services.ts (all API calls)
  components/    — Reusable UI (common/, properties/, offers/, appointments/, chat/, simulator/)
  context/       — React Context providers
  pages/         — Route pages (auth/, public/, client/, agent/, owner/, admin/, developer/)
  tests/         — Vitest test files + setup.ts
  types/         — TypeScript interfaces (single index.ts)
  utils/         — formatters.ts
```

### Adding New Routes

1. Create the page in `src/pages/{role}/`
2. Import it in `src/App.tsx`
3. Add `<Route>` under the appropriate layout (PublicLayout or DashboardLayout inside ProtectedRoute)
4. Add to the Sidebar menu in `src/components/common/Sidebar.tsx` if it's a dashboard page

### Testing (Frontend)

- Framework: Vitest with jsdom environment
- Setup file: `src/tests/setup.ts` — includes `@testing-library/jest-dom` matchers and `window.matchMedia` mock
- Libraries: `@testing-library/react`, `@testing-library/dom`, `@testing-library/jest-dom`
- Tests live in `src/tests/*.test.ts(x)` or colocated with components
- Context tests use `renderHook` from `@testing-library/react`
- Run a single test file: `npx vitest run src/tests/CurrencyContext.test.tsx`

## Backend Conventions

- **Test naming**: `[Method]_[Expected]_[Condition]` (Hungarian-style, Spanish)
- **Test pattern**: AAA (Arrange-Act-Assert) with FluentAssertions
- **Test stack**: xUnit + Moq + FluentAssertions + InMemoryDbContext for state-based testing
- **Test location**: `tests/RealEstateApp.UnitTests/Services/`, `Controllers/`, `Domain/`
- **Clean Architecture DTOs**: Para nuevos casos de uso, usar exclusivamente `DTOs/{Modulo}/` con sufijos `Request`/`Response`. Prohibido crear nuevos ViewModels en `Core.Application`.
- **Atomicidad Transaccional**: Operaciones multi-tabla deben usar `IUnitOfWork.ExecuteTransactionAsync(...)`.
- **Nullability**: Enabled project-wide
- **Target**: .NET 10.0

## Key Business Rules

- Offer acceptance is atomic: accepting one offer cascade-rejects all others for that property and registers commissions under a single unit of work.
- Owners limited to 2 active properties max
- Property codes are generated as 9-character unique identifiers (`PropertyCodeGenerator`: 3-char prefix + 6 hex chars; initial seed data uses 6-char codes)
- Agent KYC verification requires admin approval
- Subscription plans limit featured property count

## Canonical Documentation

See `docs/FICHA_TECNICA.md` (architecture & honest integration scope), `docs/INSTALACION_Y_DESPLIEGUE.md` (local & Render/Neon setup), `docs/GUIA_DEMO_Y_PRUEBAS.md`, `docs/PRESENTACION_EJECUTIVA.md`, `docs/ROADMAP.md`, and `.alr/specs/turing-upgrade/plan.md`.

## Testing & Architecture Standards

See `.agents/rules/testing_standards.md` — mandatory unit tests for every new feature/fix. `dotnet test` must pass 100% before any change is considered complete.
See `.agents/rules/architecture_standards.md` — Clean Architecture boundaries, DTO vs ViewModel conventions, and Anti-Mockitis guidelines.

## Design, Motion & E2E Support Skills

Always activate and follow the matching global design/motion/E2E skills (registered in `~/.gemini/config/AGENTS.md` and `~/.gemini/config/skills/`) before modifying UI/UX, animations, landing pages, or end-to-end verification:

- **Playwright E2E (`alr-qa-tdd`)**: `npm run test:e2e` from `src/Presentation/RealEstateApp.ClientApp/` (specs in `e2e/`, `PLAYWRIGHT_BASE_URL` supported for Render/deployed targets), delegated via `alr-qa-tdd` (`~/.gemini/config/agents/alr-qa-tdd.md` and `~/.gemini/config/skills/alr-qa-tdd/SKILL.md`).
- **Impeccable (`impeccable`)**: https://github.com/pbakaus/impeccable.git — Use for auditing, critiquing, polishing, hardening, layout, typography, accessibility, and maintaining visual coherence across `ClientApp` dashboards and components (`Operate` mode).
- **Emil Kowalski Design & Motion (`emil-design-eng` + 20 motion/UI skills)**: https://github.com/emilkowalski/skills.git — Use for micro-interactions, easing/timing, transition choreography (`animate`, `choreograph`, `gestures`), animation audits (`review-animations`, `improve-animations`, `animation-performance`), layout stability (`fix-layout-shift`), and component polish (`mobile-native`, `pick-ui-library`, `break-ui`).
- **Taste Skill (`design-taste-frontend`)**: https://github.com/Leonxlnx/taste-skill.git — Use for public landing pages, hero composition, visual hierarchy, and anti-slop review (`Persuade` surfaces).
- **Scroll-Craft (`scroll-craft`)**: https://github.com/nateherkai/scroll-craft.git — Use for scroll-driven experiences, layered hero depth planes, and desktop/mobile/reduced-motion scroll verification.


