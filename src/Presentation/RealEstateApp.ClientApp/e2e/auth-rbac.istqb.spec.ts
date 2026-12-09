import { test, expect } from './fixtures/testFixtures';
import { DEMO_USERS, installDefaultPublicApiMocks } from './fixtures/apiMocks';

test.describe('Suite 3 — RBAC & Tabla de Decisión ISTQB @regression @decision-table @security', () => {
  test.skip(!!process.env.PLAYWRIGHT_BASE_URL, 'Requiere mocks RBAC deterministas locales');

  test('TC-DT-001: usuario Anónimo al acceder a /client o /admin redirige a /login', async ({
    page,
  }) => {
    await installDefaultPublicApiMocks(page, { initialSessionUser: null });

    await page.goto('/client', { waitUntil: 'domcontentloaded' });
    await expect(page).toHaveURL(/\/login/, { timeout: 15_000 });

    await page.goto('/admin', { waitUntil: 'domcontentloaded' });
    await expect(page).toHaveURL(/\/login/, { timeout: 15_000 });
  });

  test('TC-DT-002: rol Client accede correctamente a /client', async ({ page }) => {
    await installDefaultPublicApiMocks(page, { initialSessionUser: DEMO_USERS.Client });

    await page.goto('/client', { waitUntil: 'domcontentloaded' });
    await expect(page).toHaveURL(/\/client/, { timeout: 15_000 });
    await expect(page.getByText(/Búsqueda & Favoritos/i)).toBeVisible({ timeout: 15_000 });
  });

  test('TC-DT-003: rol Client es denegado en /agent y /admin redirigiendo a /', async ({
    page,
    homePage,
  }) => {
    await installDefaultPublicApiMocks(page, { initialSessionUser: DEMO_USERS.Client });

    await page.goto('/agent', { waitUntil: 'domcontentloaded' });
    await expect(page).toHaveURL(/\/$/, { timeout: 15_000 });
    await expect(homePage.heroHeading()).toBeVisible({ timeout: 15_000 });

    await page.goto('/admin', { waitUntil: 'domcontentloaded' });
    await expect(page).toHaveURL(/\/$/, { timeout: 15_000 });
    await expect(homePage.heroHeading()).toBeVisible({ timeout: 15_000 });
  });

  test('TC-DT-004: rol Agent accede a /agent y es denegado en /admin redirigiendo a /', async ({
    page,
    homePage,
  }) => {
    await installDefaultPublicApiMocks(page, { initialSessionUser: DEMO_USERS.Agent });

    await page.goto('/agent', { waitUntil: 'domcontentloaded' });
    await expect(page).toHaveURL(/\/agent/, { timeout: 15_000 });
    await expect(page.getByText(/Panel de Agente Inmobiliario/i)).toBeVisible({ timeout: 15_000 });

    await page.goto('/admin', { waitUntil: 'domcontentloaded' });
    await expect(page).toHaveURL(/\/$/, { timeout: 15_000 });
    await expect(homePage.heroHeading()).toBeVisible({ timeout: 15_000 });
  });

  test('TC-DT-005: rol Admin accede correctamente a /admin', async ({ page }) => {
    await installDefaultPublicApiMocks(page, { initialSessionUser: DEMO_USERS.Admin });

    await page.goto('/admin', { waitUntil: 'domcontentloaded' });
    await expect(page).toHaveURL(/\/admin/, { timeout: 15_000 });
    await expect(
      page.getByRole('heading', { name: /Dashboard de KPIs y Control Global/i })
    ).toBeVisible({ timeout: 15_000 });
  });
});
