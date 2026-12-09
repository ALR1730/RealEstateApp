import type { Page } from '@playwright/test';

export const SAMPLE_PROPERTY_PUBLIC_ID_1 = '01936b1a-7c00-7000-8000-000000000101';
export const SAMPLE_PROPERTY_PUBLIC_ID_2 = '01936b1a-7c00-7000-8000-000000000102';

export interface MockAuthUser {
  id: string;
  userName: string;
  email: string;
  roles: Array<'Client' | 'Agent' | 'Admin' | 'Developer' | 'Owner'>;
  jwToken: string;
  isVerified?: boolean;
  hasError?: boolean;
  firstName?: string;
  lastName?: string;
}

export const DEMO_USERS: Record<'Client' | 'Agent' | 'Admin', MockAuthUser> = {
  Client: {
    id: 'user-client-01',
    userName: 'ClientDemo',
    email: 'client@realestate.com',
    roles: ['Client'],
    jwToken: 'mock-jwt-client-15m',
    isVerified: true,
    hasError: false,
    firstName: 'Carlos',
    lastName: 'Cliente',
  },
  Agent: {
    id: 'user-agent-01',
    userName: 'AgentDemo',
    email: 'agent@realestate.com',
    roles: ['Agent'],
    jwToken: 'mock-jwt-agent-15m',
    isVerified: true,
    hasError: false,
    firstName: 'Ana',
    lastName: 'Agente',
  },
  Admin: {
    id: 'user-admin-01',
    userName: 'AdminDemo',
    email: 'admin@realestate.com',
    roles: ['Admin'],
    jwToken: 'mock-jwt-admin-15m',
    isVerified: true,
    hasError: false,
    firstName: 'Admin',
    lastName: 'Ejecutivo',
  },
};

export const SAMPLE_PROPERTIES = [
  {
    publicId: SAMPLE_PROPERTY_PUBLIC_ID_1,
    name: 'Torre Residencial Piantini',
    code: 'APT901',
    propertyTypeId: 1,
    propertyTypeName: 'Apartamento',
    saleTypeId: 1,
    saleTypeName: 'Venta Directa',
    provinceName: 'Distrito Nacional',
    municipalityName: 'Santo Domingo de Guzmán',
    sector: 'Piantini',
    fullAddress: 'Calle Federico Geraldino #88, Piantini',
    price: 12500000,
    rooms: 3,
    bathrooms: 3,
    sizeInMeters: 215,
    status: 'Disponible',
    isFeatured: true,
    agentId: 'user-agent-01',
    agentName: 'Ana Agente',
    images: ['https://placehold.co/800x600/0f172a/10b981?text=Piantini'],
    improvements: ['Piscina', 'Gimnasio'],
  },
  {
    publicId: SAMPLE_PROPERTY_PUBLIC_ID_2,
    name: 'Villa Punta Cana Resort',
    code: 'VIL902',
    propertyTypeId: 2,
    propertyTypeName: 'Villa',
    saleTypeId: 1,
    saleTypeName: 'Venta Directa',
    provinceName: 'La Altagracia',
    municipalityName: 'Higüey',
    sector: 'Punta Cana',
    fullAddress: 'Boulevard Turístico Km 12, Punta Cana',
    price: 24800000,
    rooms: 4,
    bathrooms: 4,
    sizeInMeters: 420,
    status: 'Disponible',
    isFeatured: true,
    agentId: 'user-agent-01',
    agentName: 'Ana Agente',
    images: ['https://placehold.co/800x600/0f172a/10b981?text=Punta+Cana'],
    improvements: ['Terraza', 'Seguridad 24/7'],
  },
];

export interface PublicApiMockOptions {
  propertiesOverride?: {
    status?: number;
    items?: typeof SAMPLE_PROPERTIES;
    totalCount?: number;
  };
  initialSessionUser?: MockAuthUser | null;
  allowLoginForRoles?: Array<'Client' | 'Agent' | 'Admin'>;
  rejectCredentials?: boolean;
}

export async function installDefaultPublicApiMocks(
  page: Page,
  options: PublicApiMockOptions = {}
): Promise<{ getRevokeCalled: () => boolean }> {
  let activeSessionUser: MockAuthUser | null = options.initialSessionUser ?? null;
  let revokeCalled = false;

  await page.route('**/hubs/**', (route) => route.abort());

  await page.route('**/api/v1/**', async (route) => {
    const request = route.request();
    const url = request.url();
    const method = request.method();

    if (url.includes('/currency/rates')) {
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          baseCurrency: 'USD',
          targetCurrency: 'DOP',
          exchangeRate: 61.45,
          formattedRate: '1 USD = 61.45 RD$',
        }),
      });
    }

    if (url.includes('/account/authenticate') && method === 'POST') {
      if (options.rejectCredentials) {
        return route.fulfill({
          status: 400,
          contentType: 'application/json',
          body: JSON.stringify({ hasError: true, error: 'Credenciales inválidas.' }),
        });
      }

      let email = '';
      try {
        const parsed = request.postDataJSON() as { email?: string; password?: string };
        email = (parsed?.email || '').toLowerCase();
      } catch {
        email = '';
      }

      const matchedRole = (Object.keys(DEMO_USERS) as Array<'Client' | 'Agent' | 'Admin'>).find(
        (role) => DEMO_USERS[role].email.toLowerCase() === email
      );

      if (!matchedRole) {
        return route.fulfill({
          status: 400,
          contentType: 'application/json',
          body: JSON.stringify({ hasError: true, error: 'Credenciales inválidas.' }),
        });
      }

      activeSessionUser = DEMO_USERS[matchedRole];
      revokeCalled = false;
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(activeSessionUser),
      });
    }

    if (url.includes('/account/refresh') && method === 'POST') {
      if (!activeSessionUser) {
        return route.fulfill({
          status: 401,
          contentType: 'application/json',
          body: JSON.stringify({ hasError: true, error: 'Refresh token no presente.' }),
        });
      }

      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify(activeSessionUser),
      });
    }

    if (url.includes('/account/revoke') && method === 'POST') {
      activeSessionUser = null;
      revokeCalled = true;
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ success: true }),
      });
    }

    if (url.includes('/account/profile')) {
      if (!activeSessionUser) {
        return route.fulfill({ status: 401, contentType: 'application/json', body: '{}' });
      }
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          firstName: activeSessionUser.firstName,
          lastName: activeSessionUser.lastName,
          phone: '8095550101',
          profilePictureUrl: '',
        }),
      });
    }

    if (url.includes('/properties')) {
      if (options.propertiesOverride?.status && options.propertiesOverride.status >= 400) {
        return route.fulfill({
          status: options.propertiesOverride.status,
          contentType: 'application/json',
          body: JSON.stringify({ hasError: true, error: 'Error interno simulado.' }),
        });
      }

      if (url.includes('/properties/my-properties')) {
        return route.fulfill({ status: 200, contentType: 'application/json', body: '[]' });
      }

      const items = options.propertiesOverride?.items ?? SAMPLE_PROPERTIES;
      const totalCount = options.propertiesOverride?.totalCount ?? items.length;
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          items,
          page: 1,
          pageSize: 12,
          totalCount,
          totalPages: totalCount > 0 ? 1 : 0,
          hasPreviousPage: false,
          hasNextPage: false,
        }),
      });
    }

    if (url.includes('/admin/dashboard-kpis')) {
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          totalAvailableProperties: 12,
          totalReservedProperties: 3,
          totalSoldProperties: 5,
          totalActiveAgents: 4,
          totalInactiveAgents: 1,
          totalClients: 20,
          totalDevelopers: 2,
          totalProperties: 20,
          propertiesByType: [{ typeName: 'Apartamento', count: 10 }],
        }),
      });
    }

    if (url.includes('/commissions/my-commissions/summary')) {
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          totalCount: 0,
          totalAmount: 0,
          pendingCount: 0,
          pendingAmount: 0,
          paidCount: 0,
          paidAmount: 0,
          averageRate: 0,
        }),
      });
    }

    if (url.includes('/aisearch/suggestions')) {
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ suggestions: ['Apartamento en Piantini', 'Villa en Punta Cana'] }),
      });
    }

    return route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify([]),
    });
  });

  return {
    getRevokeCalled: () => revokeCalled,
  };
}
