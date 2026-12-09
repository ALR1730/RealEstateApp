import { test, expect } from './fixtures/testFixtures';
import { installDefaultPublicApiMocks } from './fixtures/apiMocks';

test.describe('Suite 1 — Smoke E2E @smoke', () => {
  test.beforeEach(async ({ page }) => {
    if (!process.env.PLAYWRIGHT_BASE_URL) {
      await installDefaultPublicApiMocks(page);
    }
  });

  test('TC-SMK-001: carga la página de inicio sin errores no capturados y hero visible', async ({
    homePage,
  }) => {
    await homePage.goto();
    await homePage.assertHeroVisible();
  });

  test('TC-SMK-002: renderiza /login y permite autocompletado rápido de demostración', async ({
    loginPage,
  }) => {
    await loginPage.goto();

    await expect(loginPage.heading()).toBeVisible({ timeout: 15_000 });
    await expect(loginPage.emailInput()).toBeVisible();
    await expect(loginPage.passwordInput()).toBeVisible();
    await expect(loginPage.submitButton()).toBeVisible();

    await loginPage.clickDemoRole(/client@realestate\.com/i);

    await expect(loginPage.emailInput()).toHaveValue('client@realestate.com');
    await expect(loginPage.passwordInput()).toHaveValue('Client123!');
  });

  test('TC-SMK-003: renderiza el simulador hipotecario en RD$ y recalcula con inicial de 30%', async ({
    simulatorPage,
  }) => {
    await simulatorPage.goto();
    await simulatorPage.assertLoaded();

    await simulatorPage.selectDownPaymentPreset(30);
    await simulatorPage.assertDownPaymentLabel(30);
    await simulatorPage.assertNoNaNValues();
  });
});
