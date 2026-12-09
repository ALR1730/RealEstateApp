import { test, expect } from './fixtures/testFixtures';
import { DEMO_USERS, installDefaultPublicApiMocks } from './fixtures/apiMocks';

test.describe('Suite 4 — Transición de Estados de Sesión ISTQB @regression @state-transition @security', () => {
  test.skip(!!process.env.PLAYWRIGHT_BASE_URL, 'Requiere mocks de sesión locales');

  test('TC-ST-001: credenciales inválidas muestran error y mantienen ruta /login', async ({
    page,
    loginPage,
  }) => {
    await installDefaultPublicApiMocks(page, { rejectCredentials: true });

    await loginPage.goto();
    await loginPage.loginWith('client@realestate.com', 'WrongPass123!');

    await loginPage.assertErrorVisible();
    await expect(page).toHaveURL(/\/login/);
  });

  test('TC-ST-002: login válido redirige a /client sin persistir JWT en localStorage ni sessionStorage', async ({
    page,
    loginPage,
  }) => {
    await installDefaultPublicApiMocks(page);

    await loginPage.goto();
    await loginPage.loginWith('client@realestate.com', 'Client123!');

    await expect(page).toHaveURL(/\/client/, { timeout: 15_000 });
    await expect(page.getByText(/Búsqueda & Favoritos/i)).toBeVisible({ timeout: 15_000 });

    const storageAudit = await page.evaluate(() => {
      const inspectStorage = (storage: Storage) => {
        const keys: string[] = [];
        const values: string[] = [];
        for (let i = 0; i < storage.length; i += 1) {
          const key = storage.key(i);
          if (key) {
            keys.push(key);
            values.push(storage.getItem(key) ?? '');
          }
        }
        return { keys, values };
      };

      return {
        local: inspectStorage(window.localStorage),
        session: inspectStorage(window.sessionStorage),
      };
    });

    const forbiddenKeyPattern = /(jwt|token|realestate_jwt_token)/i;
    for (const key of [...storageAudit.local.keys, ...storageAudit.session.keys]) {
      expect(key).not.toMatch(forbiddenKeyPattern);
    }
    for (const val of [...storageAudit.local.values, ...storageAudit.session.values]) {
      expect(val).not.toContain('mock-jwt');
    }
  });

  test('TC-ST-003: recarga con sesión activa restaura autenticación vía /account/refresh y permanece en /client', async ({
    page,
  }) => {
    await installDefaultPublicApiMocks(page, { initialSessionUser: DEMO_USERS.Client });

    await page.goto('/client', { waitUntil: 'domcontentloaded' });
    await expect(page).toHaveURL(/\/client/, { timeout: 15_000 });
    await expect(page.getByText(/Búsqueda & Favoritos/i)).toBeVisible({ timeout: 15_000 });

    await page.reload({ waitUntil: 'domcontentloaded' });
    await expect(page).toHaveURL(/\/client/, { timeout: 15_000 });
    await expect(page.getByText(/Búsqueda & Favoritos/i)).toBeVisible({ timeout: 15_000 });
  });

  test('TC-ST-004: logout invoca /account/revoke y bloquea retorno a /client redirigiendo a /login', async ({
    page,
    loginPage,
  }) => {
    const { getRevokeCalled } = await installDefaultPublicApiMocks(page, {
      initialSessionUser: DEMO_USERS.Client,
    });

    await page.goto('/client', { waitUntil: 'domcontentloaded' });
    await expect(page).toHaveURL(/\/client/, { timeout: 15_000 });
    await expect(page.getByText(/Búsqueda & Favoritos/i)).toBeVisible({ timeout: 15_000 });

    await loginPage.openUserMenuAndLogout('CL');

    await expect.poll(() => getRevokeCalled(), { timeout: 10_000 }).toBe(true);

    await page.goto('/client', { waitUntil: 'domcontentloaded' });
    await expect(page).toHaveURL(/\/login/, { timeout: 15_000 });
  });
});
