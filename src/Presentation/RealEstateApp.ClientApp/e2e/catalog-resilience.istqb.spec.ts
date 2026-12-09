import { test, expect } from './fixtures/testFixtures';
import { installDefaultPublicApiMocks } from './fixtures/apiMocks';

test.describe('Suite 5 — Catálogo y Resiliencia ISTQB (EP & Error Guessing) @regression @ep @error-guessing', () => {
  test.skip(!!process.env.PLAYWRIGHT_BASE_URL, 'Requiere escenarios controlados locales');

  test('TC-EG-001: ruta heredada /properties redirige a /catalog y enlaces exponen UUID sin enteros secuenciales', async ({
    page,
    catalogPage,
  }) => {
    await installDefaultPublicApiMocks(page);

    await catalogPage.gotoLegacyPropertiesRoute();
    await expect(page).toHaveURL(/\/catalog/, { timeout: 15_000 });
    await catalogPage.assertCatalogHeadingVisible();
    await expect(catalogPage.propertyLinks().first()).toBeVisible({ timeout: 15_000 });
    await catalogPage.assertAllPropertyLinksUseUuid();
  });

  test('TC-EG-002: catálogo vacío (items: [], totalCount: 0) renderiza UI limpia sin tarjetas rotas ni pageerror', async ({
    page,
    catalogPage,
  }) => {
    await installDefaultPublicApiMocks(page, {
      propertiesOverride: { items: [], totalCount: 0 },
    });

    await catalogPage.goto();
    await catalogPage.assertCatalogHeadingVisible();
    await expect(catalogPage.propertyLinks()).toHaveCount(0);
  });

  test('TC-EG-003: fallo HTTP 500 en /api/v1/properties mantiene interfaz estable sin pageerror', async ({
    page,
    catalogPage,
  }) => {
    await installDefaultPublicApiMocks(page, {
      propertiesOverride: { status: 500 },
    });

    await catalogPage.goto();
    await catalogPage.assertCatalogHeadingVisible();
    await expect(catalogPage.propertyLinks()).toHaveCount(0);
  });

  test('TC-EG-004: ruta inexistente renderiza página 404 con enlace funcional Ir al Inicio', async ({
    page,
    homePage,
  }) => {
    await installDefaultPublicApiMocks(page);

    await page.goto('/ruta-inexistente-istqb-404', { waitUntil: 'domcontentloaded' });

    await expect(page.getByText(/Página No Encontrada/i)).toBeVisible({ timeout: 15_000 });

    const homeLink = page.getByRole('link', { name: /Ir al Inicio/i });
    await expect(homeLink).toBeVisible();
    await expect(homeLink).toHaveAttribute('href', '/');

    await homeLink.click();
    await expect(page).toHaveURL(/\/$/);
    await homePage.assertHeroVisible();
  });
});
