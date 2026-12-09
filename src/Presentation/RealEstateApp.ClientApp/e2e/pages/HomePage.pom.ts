import { expect, type Locator, type Page } from '@playwright/test';

export class HomePage {
  constructor(private readonly page: Page) {}

  async goto(): Promise<void> {
    await this.page.goto('/', { waitUntil: 'domcontentloaded' });
  }

  heroHeading(): Locator {
    return this.page.getByRole('heading', { name: /República Dominicana/i });
  }

  quickSearchButton(): Locator {
    return this.page.getByRole('button', { name: /Búsqueda Rápida/i });
  }

  propertyDetailLinks(): Locator {
    return this.page.locator('a[href^="/property/"]');
  }

  async assertHeroVisible(): Promise<void> {
    await expect(this.heroHeading()).toBeVisible({ timeout: 15_000 });
    await expect(this.quickSearchButton()).toBeVisible();
  }
}
