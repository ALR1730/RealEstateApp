import { test, expect } from '@playwright/test';

test.describe('RealEstateApp SPA — Smoke E2E', () => {
  test.beforeEach(async ({ page }) => {
    if (!process.env.PLAYWRIGHT_BASE_URL) {
      await page.route('**/api/v1/**', async (route) => {
        const url = route.request().url();
        if (url.includes('/currency/rates')) {
          return route.fulfill({
            status: 200,
            contentType: 'application/json',
            body: JSON.stringify({ base: 'USD', target: 'DOP', exchangeRate: 58.5 }),
          });
        }
        if (url.includes('/properties')) {
          return route.fulfill({
            status: 200,
            contentType: 'application/json',
            body: JSON.stringify({
              items: [],
              page: 1,
              pageSize: 6,
              totalCount: 0,
              totalPages: 0,
              hasPreviousPage: false,
              hasNextPage: false,
            }),
          });
        }
        return route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify([]),
        });
      });
    }
  });

  test('carga la página de inicio sin errores no capturados', async ({ page }) => {
    const pageErrors: string[] = [];
    page.on('pageerror', (err) => pageErrors.push(err.message));

    await page.goto('/', { waitUntil: 'domcontentloaded' });

    await expect(
      page.getByRole('heading', { name: /República Dominicana/i })
    ).toBeVisible({ timeout: 15_000 });
    await expect(page.getByRole('button', { name: /Búsqueda Rápida/i })).toBeVisible();
    expect(pageErrors).toEqual([]);
  });

  test('renderiza el formulario de login y permite autocompletado rápido', async ({ page }) => {
    await page.goto('/login', { waitUntil: 'domcontentloaded' });

    await expect(page.getByRole('heading', { name: /Iniciar Sesión/i })).toBeVisible({
      timeout: 15_000,
    });

    const emailInput = page.getByPlaceholder('ejemplo@realestate.com');
    const passwordInput = page.getByPlaceholder('••••••••');

    await expect(emailInput).toBeVisible();
    await expect(passwordInput).toBeVisible();
    await expect(page.getByRole('button', { name: /Entrar a la Plataforma/i })).toBeVisible();

    await page.getByRole('button', { name: /client@realestate\.com/i }).click();
    await expect(emailInput).toHaveValue('client@realestate.com');
    await expect(passwordInput).toHaveValue('Client123!');
  });

  test('renderiza el simulador hipotecario en RD$ y actualiza el inicial', async ({ page }) => {
    await page.goto('/simulator', { waitUntil: 'domcontentloaded' });

    await expect(
      page.getByRole('heading', { name: /Simulador de Préstamos Hipotecarios en RD\$/i })
    ).toBeVisible({ timeout: 15_000 });
    await expect(
      page.getByRole('heading', { name: /Simulador Hipotecario/i })
    ).toBeVisible();

    await page.getByRole('button', { name: '30%', exact: true }).click();
    await expect(page.getByText(/Inicial \(30%\)/i)).toBeVisible();
  });
});
