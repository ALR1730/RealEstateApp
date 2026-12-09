import { expect, type Locator, type Page } from '@playwright/test';

export class SimulatorPage {
  constructor(private readonly page: Page) {}

  async goto(): Promise<void> {
    await this.page.goto('/simulator', { waitUntil: 'domcontentloaded' });
  }

  heroHeading(): Locator {
    return this.page.getByRole('heading', { name: /Simulador de Préstamos Hipotecarios en RD\$/i });
  }

  calculatorHeading(): Locator {
    return this.page.getByRole('heading', { name: /Simulador Hipotecario/i });
  }

  priceInput(): Locator {
    return this.page.getByRole('spinbutton').first();
  }

  downPaymentSlider(): Locator {
    return this.page.getByRole('slider').nth(1);
  }

  async setPrice(amount: number): Promise<void> {
    const input = this.priceInput();
    await input.fill(String(amount));
  }

  async selectDownPaymentPreset(percent: 10 | 20 | 30 | 40): Promise<void> {
    await this.page.getByRole('button', { name: `${percent}%`, exact: true }).click();
  }

  async setDownPaymentRange(percent: number): Promise<void> {
    await this.downPaymentSlider().fill(String(percent));
  }

  async toggleAmortizationTable(): Promise<void> {
    await this.page.getByRole('button', { name: /Tabla de Amortización/i }).click();
  }

  async assertLoaded(): Promise<void> {
    await expect(this.heroHeading()).toBeVisible({ timeout: 15_000 });
    await expect(this.calculatorHeading()).toBeVisible();
  }

  async assertDownPaymentLabel(percent: number): Promise<void> {
    await expect(this.page.getByText(new RegExp(`Inicial \\(${percent}%\\)`, 'i'))).toBeVisible();
  }

  async assertNoNaNValues(): Promise<void> {
    const text = await this.page.locator('main').innerText();
    expect(text).not.toMatch(/\bNaN\b/);
    expect(text).not.toMatch(/\bInfinity\b/);
  }

  async assertAmortizationTableVisible(): Promise<void> {
    await expect(this.page.getByRole('table')).toBeVisible();
  }
}
