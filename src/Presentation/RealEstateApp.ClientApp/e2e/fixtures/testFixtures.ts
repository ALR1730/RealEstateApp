import { test as base, expect } from '@playwright/test';
import { HomePage } from '../pages/HomePage.pom';
import { LoginPage } from '../pages/LoginPage.pom';
import { CatalogPage } from '../pages/CatalogPage.pom';
import { SimulatorPage } from '../pages/SimulatorPage.pom';

export interface AppFixtures {
  homePage: HomePage;
  loginPage: LoginPage;
  catalogPage: CatalogPage;
  simulatorPage: SimulatorPage;
  guardPageErrors: void;
}

export const test = base.extend<AppFixtures>({
  guardPageErrors: [
    async ({ page }, use) => {
      const pageErrors: string[] = [];
      page.on('pageerror', (err) => pageErrors.push(err.message));
      await use();
      expect(pageErrors, 'No debe existir ningún pageerror JavaScript no capturado').toEqual([]);
    },
    { auto: true },
  ],
  homePage: async ({ page }, use) => {
    await use(new HomePage(page));
  },
  loginPage: async ({ page }, use) => {
    await use(new LoginPage(page));
  },
  catalogPage: async ({ page }, use) => {
    await use(new CatalogPage(page));
  },
  simulatorPage: async ({ page }, use) => {
    await use(new SimulatorPage(page));
  },
});

export { expect };
