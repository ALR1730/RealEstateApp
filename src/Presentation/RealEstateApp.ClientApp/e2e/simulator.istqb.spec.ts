import { test, expect } from './fixtures/testFixtures';
import { installDefaultPublicApiMocks } from './fixtures/apiMocks';

test.describe('Suite 2 — Simulador Hipotecario ISTQB (EP & BVA) @regression @ep @bva', () => {
  test.beforeEach(async ({ page }) => {
    if (!process.env.PLAYWRIGHT_BASE_URL) {
      await installDefaultPublicApiMocks(page);
    }
  });

  test('TC-EP-001: partición válida por defecto (RD$ 5,500,000 y 20% inicial) calcula cuota en RD$ sin NaN', async ({
    page,
    simulatorPage,
  }) => {
    await simulatorPage.goto();
    await simulatorPage.assertLoaded();

    await expect(simulatorPage.priceInput()).toHaveValue('5500000');
    await simulatorPage.assertDownPaymentLabel(20);
    await expect(page.locator('main')).toContainText(/RD\$/);
    await simulatorPage.assertNoNaNValues();
  });

  test('TC-EP-002: partición inválida (entrada negativa -1000 en precio) saneada sin NaN ni excepción', async ({
    simulatorPage,
  }) => {
    await simulatorPage.goto();
    await simulatorPage.assertLoaded();

    await simulatorPage.setPrice(-1000);

    const sanitizedValue = Number(await simulatorPage.priceInput().inputValue());
    expect(sanitizedValue).toBeGreaterThanOrEqual(0);
    await simulatorPage.assertNoNaNValues();
  });

  test('TC-BVA-001: precio en límite inferior (500,000 RD$) mantiene cálculos válidos sin NaN', async ({
    page,
    simulatorPage,
  }) => {
    await simulatorPage.goto();
    await simulatorPage.assertLoaded();

    await simulatorPage.setPrice(500000);

    await expect(simulatorPage.priceInput()).toHaveValue('500000');
    await expect(page.locator('main')).toContainText(/RD\$/);
    await simulatorPage.assertNoNaNValues();
  });

  test('TC-BVA-002: precio en límite superior (50,000,000 RD$) mantiene cálculos válidos sin NaN', async ({
    page,
    simulatorPage,
  }) => {
    await simulatorPage.goto();
    await simulatorPage.assertLoaded();

    await simulatorPage.setPrice(50000000);

    await expect(simulatorPage.priceInput()).toHaveValue('50000000');
    await expect(page.locator('main')).toContainText(/RD\$/);
    await simulatorPage.assertNoNaNValues();
  });

  test('TC-BVA-003: inicial en fronteras 10%, 20%, 30%, 40% y 80% actualiza etiqueta y porcentaje a financiar', async ({
    page,
    simulatorPage,
  }) => {
    await simulatorPage.goto();
    await simulatorPage.assertLoaded();

    const presets: Array<10 | 20 | 30 | 40> = [10, 20, 30, 40];
    for (const percent of presets) {
      await simulatorPage.selectDownPaymentPreset(percent);
      await simulatorPage.assertDownPaymentLabel(percent);
      await expect(page.locator('main')).toContainText(`${100 - percent}%`);
      await simulatorPage.assertNoNaNValues();
    }

    await simulatorPage.setDownPaymentRange(80);
    await simulatorPage.assertDownPaymentLabel(80);
    await expect(page.locator('main')).toContainText('20%');
    await simulatorPage.assertNoNaNValues();
  });

  test('TC-BVA-004: tabla de amortización despliega cuotas de los 20 años (240 meses) sin valores corruptos', async ({
    page,
    simulatorPage,
  }) => {
    await simulatorPage.goto();
    await simulatorPage.assertLoaded();

    await simulatorPage.toggleAmortizationTable();
    await simulatorPage.assertAmortizationTableVisible();

    await expect(page.getByText(/Año 1 de 20/i)).toBeVisible();
    await expect(page.locator('table tbody tr')).toHaveCount(12);
    await simulatorPage.assertNoNaNValues();

    await page.getByRole('button', { name: /Siguiente Año/i }).click();
    await expect(page.getByText(/Año 2 de 20/i)).toBeVisible();
    await expect(page.locator('table tbody tr')).toHaveCount(12);
    await expect(page.locator('table tbody')).toContainText('Mes 13');
    await expect(page.locator('table tbody')).toContainText('Mes 24');
    await simulatorPage.assertNoNaNValues();
  });
});
