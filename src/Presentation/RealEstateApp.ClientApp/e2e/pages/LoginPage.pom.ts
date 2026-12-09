import { expect, type Locator, type Page } from '@playwright/test';

export class LoginPage {
  constructor(private readonly page: Page) {}

  async goto(): Promise<void> {
    await this.page.goto('/login', { waitUntil: 'domcontentloaded' });
  }

  heading(): Locator {
    return this.page.getByRole('heading', { name: /Iniciar Sesión/i });
  }

  emailInput(): Locator {
    return this.page.getByPlaceholder('ejemplo@realestate.com');
  }

  passwordInput(): Locator {
    return this.page.getByPlaceholder('••••••••');
  }

  submitButton(): Locator {
    return this.page.getByRole('button', { name: /Entrar a la Plataforma/i });
  }

  async clickDemoRole(emailPattern: RegExp): Promise<void> {
    await this.page.getByRole('button', { name: emailPattern }).click();
  }

  async fillCredentials(email: string, password: string): Promise<void> {
    await this.emailInput().fill(email);
    await this.passwordInput().fill(password);
  }

  async submit(): Promise<void> {
    await this.submitButton().click();
  }

  async loginWith(email: string, password: string): Promise<void> {
    await expect(this.heading()).toBeVisible({ timeout: 15_000 });
    await this.fillCredentials(email, password);
    await this.submit();
  }

  async assertErrorVisible(pattern: RegExp = /inválid|incorrect|error/i): Promise<void> {
    await expect(this.page.getByText(pattern).first()).toBeVisible({ timeout: 10_000 });
  }

  async openUserMenuAndLogout(userInitials = 'CL'): Promise<void> {
    await this.page.getByRole('button', { name: new RegExp(userInitials, 'i') }).click();
    await this.page.getByRole('button', { name: /Cerrar Sesión/i }).click();
  }
}
