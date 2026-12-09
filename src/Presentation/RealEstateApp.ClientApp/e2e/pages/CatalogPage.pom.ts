import { expect, type Locator, type Page } from '@playwright/test';

const UUID_PATH_REGEX = /^\/property\/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export class CatalogPage {
  constructor(private readonly page: Page) {}

  async goto(queryString = ''): Promise<void> {
    const suffix = queryString ? `?${queryString.replace(/^\?/, '')}` : '';
    await this.page.goto(`/catalog${suffix}`, { waitUntil: 'domcontentloaded' });
  }

  async gotoLegacyPropertiesRoute(): Promise<void> {
    await this.page.goto('/properties', { waitUntil: 'domcontentloaded' });
  }

  heading(): Locator {
    return this.page.getByRole('heading', { name: /Propiedades Exclusivas en RD\$/i });
  }

  propertyLinks(): Locator {
    return this.page.locator('a[href^="/property/"]');
  }

  async assertCatalogHeadingVisible(): Promise<void> {
    await expect(this.heading()).toBeVisible({ timeout: 15_000 });
  }

  async assertAllPropertyLinksUseUuid(): Promise<void> {
    const links = this.propertyLinks();
    const count = await links.count();
    expect(count).toBeGreaterThan(0);

    for (let i = 0; i < count; i += 1) {
      const href = await links.nth(i).getAttribute('href');
      expect(href).toMatch(UUID_PATH_REGEX);
    }
  }
}
