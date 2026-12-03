import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';
import { renderHook, act, waitFor } from '@testing-library/react';
import React from 'react';
import axios, { AxiosError, AxiosHeaders, AxiosResponse, InternalAxiosRequestConfig } from 'axios';
import { AuthProvider, useAuth } from '../context/AuthContext';
import { authService } from '../api/services';
import { apiClient } from '../api/axiosClient';
import { getAccessToken, setAccessToken, clearAccessToken } from '../api/tokenStore';
import { AuthResponse } from '../types';

const wrapper: React.FC<{ children: React.ReactNode }> = ({ children }) => (
  <AuthProvider>{children}</AuthProvider>
);

const buildAuthResponse = (overrides: Partial<AuthResponse> = {}): AuthResponse => ({
  id: 'user-1',
  userName: 'agent1',
  email: 'agent1@realestate.test',
  roles: ['Agent'],
  isVerified: true,
  jwToken: 'jwt-access-token-15m',
  hasError: false,
  ...overrides,
});

const buildAxiosError = (status: number, config: InternalAxiosRequestConfig): AxiosError => {
  const response: AxiosResponse = {
    status,
    statusText: status === 401 ? 'Unauthorized' : 'Error',
    headers: {},
    config,
    data: {},
  };
  return new AxiosError(`Request failed with status code ${status}`, 'ERR_BAD_REQUEST', config, undefined, response);
};

const readAuthHeader = (config: InternalAxiosRequestConfig): unknown => {
  if (!config.headers) return undefined;
  if (typeof (config.headers as AxiosHeaders).get === 'function') {
    return (config.headers as AxiosHeaders).get('Authorization');
  }
  return (config.headers as Record<string, unknown>).Authorization;
};

describe('tokenStore (memoria JS sin persistencia en Web Storage)', () => {
  beforeEach(() => {
    clearAccessToken();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('almacena, lee y limpia el access token solo en memoria', () => {
    const localSetSpy = vi.spyOn(Storage.prototype, 'setItem');

    expect(getAccessToken()).toBeNull();

    setAccessToken('mem-token-abc');
    expect(getAccessToken()).toBe('mem-token-abc');

    clearAccessToken();
    expect(getAccessToken()).toBeNull();

    setAccessToken('mem-token-xyz');
    setAccessToken(null);
    expect(getAccessToken()).toBeNull();

    expect(localSetSpy).not.toHaveBeenCalled();
    expect(localStorage.length).toBe(0);
    expect(sessionStorage.length).toBe(0);
  });
});

describe('AuthContext (sesión en memoria, refresh silencioso y sin localStorage)', () => {
  beforeEach(() => {
    clearAccessToken();
    localStorage.clear();
    sessionStorage.clear();
    vi.restoreAllMocks();
  });

  afterEach(() => {
    clearAccessToken();
    vi.restoreAllMocks();
  });

  it('limpia claves heredadas en localStorage al montar y restaura sesión silenciosamente con refreshSession', async () => {
    localStorage.setItem('realestate_jwt_token', 'legacy-leaked-token');
    localStorage.setItem('realestate_user', JSON.stringify({ id: 'legacy' }));

    const refreshed = buildAuthResponse({ jwToken: 'restored-jwt-15m' });
    const refreshSpy = vi.spyOn(authService, 'refreshSession').mockResolvedValue(refreshed);
    vi.spyOn(authService, 'getProfile').mockResolvedValue({
      firstName: 'Ana',
      lastName: 'Lopez',
      phone: '8095551234',
      profilePictureUrl: '/uploads/ana.jpg',
    });

    const { result } = renderHook(() => useAuth(), { wrapper });

    await waitFor(() => {
      expect(result.current.isLoading).toBe(false);
    });

    expect(refreshSpy).toHaveBeenCalledTimes(1);
    expect(result.current.isAuthenticated).toBe(true);
    expect(result.current.token).toBe('restored-jwt-15m');
    expect(getAccessToken()).toBe('restored-jwt-15m');
    expect(result.current.user?.email).toBe('agent1@realestate.test');
    expect(result.current.user?.firstName).toBe('Ana');
    expect(localStorage.getItem('realestate_jwt_token')).toBeNull();
    expect(localStorage.getItem('realestate_user')).toBeNull();
  });

  it('queda como no autenticado sin error si el refresh silencioso al montar falla con 401', async () => {
    vi.spyOn(authService, 'refreshSession').mockRejectedValue(new Error('401 Unauthorized'));

    const { result } = renderHook(() => useAuth(), { wrapper });

    await waitFor(() => {
      expect(result.current.isLoading).toBe(false);
    });

    expect(result.current.isAuthenticated).toBe(false);
    expect(result.current.token).toBeNull();
    expect(result.current.user).toBeNull();
    expect(getAccessToken()).toBeNull();
  });

  it('login guarda el token únicamente en memoria y estado React con cero escrituras a localStorage/sessionStorage', async () => {
    vi.spyOn(authService, 'refreshSession').mockRejectedValue(new Error('401'));
    const loginPayload = buildAuthResponse({
      id: 'client-7',
      userName: 'client7',
      email: 'client7@realestate.test',
      roles: ['Client'],
      jwToken: 'fresh-login-jwt',
    });
    const loginSpy = vi.spyOn(authService, 'login').mockResolvedValue(loginPayload);
    const storageSetSpy = vi.spyOn(Storage.prototype, 'setItem');

    const { result } = renderHook(() => useAuth(), { wrapper });
    await waitFor(() => expect(result.current.isLoading).toBe(false));

    let response: AuthResponse | undefined;
    await act(async () => {
      response = await result.current.login('client7@realestate.test', 'Password123!');
    });

    expect(loginSpy).toHaveBeenCalledWith('client7@realestate.test', 'Password123!');
    expect(response?.jwToken).toBe('fresh-login-jwt');
    expect(result.current.isAuthenticated).toBe(true);
    expect(result.current.token).toBe('fresh-login-jwt');
    expect(getAccessToken()).toBe('fresh-login-jwt');
    expect(result.current.user?.id).toBe('client-7');
    expect(storageSetSpy).not.toHaveBeenCalled();
    expect(localStorage.length).toBe(0);
    expect(sessionStorage.length).toBe(0);
  });

  it('logout limpia el token en memoria y llama a authService.revokeSession', async () => {
    vi.spyOn(authService, 'refreshSession').mockResolvedValue(buildAuthResponse({ jwToken: 'active-jwt' }));
    vi.spyOn(authService, 'getProfile').mockResolvedValue(null);
    const revokeSpy = vi.spyOn(authService, 'revokeSession').mockResolvedValue(undefined);

    const { result } = renderHook(() => useAuth(), { wrapper });
    await waitFor(() => expect(result.current.isAuthenticated).toBe(true));

    await act(async () => {
      result.current.logout();
    });

    expect(revokeSpy).toHaveBeenCalledTimes(1);
    expect(result.current.isAuthenticated).toBe(false);
    expect(result.current.token).toBeNull();
    expect(result.current.user).toBeNull();
    expect(getAccessToken()).toBeNull();
  });

  it('sincroniza estado React al recibir evento auth:token-refreshed y limpia al recibir auth:logout', async () => {
    vi.spyOn(authService, 'refreshSession').mockRejectedValue(new Error('401'));
    const storageSetSpy = vi.spyOn(Storage.prototype, 'setItem');

    const { result } = renderHook(() => useAuth(), { wrapper });
    await waitFor(() => expect(result.current.isLoading).toBe(false));

    const refreshedDetail = buildAuthResponse({ jwToken: 'rotated-event-jwt' });
    act(() => {
      window.dispatchEvent(new CustomEvent('auth:token-refreshed', { detail: refreshedDetail }));
    });

    expect(result.current.token).toBe('rotated-event-jwt');
    expect(result.current.isAuthenticated).toBe(true);
    expect(storageSetSpy).not.toHaveBeenCalled();

    act(() => {
      window.dispatchEvent(new Event('auth:logout'));
    });

    expect(result.current.isAuthenticated).toBe(false);
    expect(result.current.token).toBeNull();
  });
});

describe('axiosClient & authService (withCredentials, Bearer en memoria y deduplicación 401 -> /account/refresh)', () => {
  const originalApiAdapter = apiClient.defaults.adapter;
  const originalAxiosAdapter = axios.defaults.adapter;

  beforeEach(() => {
    clearAccessToken();
    localStorage.clear();
    sessionStorage.clear();
    vi.restoreAllMocks();
  });

  afterEach(() => {
    apiClient.defaults.adapter = originalApiAdapter;
    axios.defaults.adapter = originalAxiosAdapter;
    clearAccessToken();
    vi.restoreAllMocks();
  });

  it('configura withCredentials=true e inyecta Authorization desde tokenStore en memoria', async () => {
    expect(apiClient.defaults.withCredentials).toBe(true);
    setAccessToken('in-memory-jwt-999');

    let capturedAuthHeader: unknown;
    let capturedWithCredentials: boolean | undefined;

    apiClient.defaults.adapter = async (config) => {
      capturedAuthHeader = readAuthHeader(config);
      capturedWithCredentials = config.withCredentials;
      return {
        status: 200,
        statusText: 'OK',
        headers: {},
        config,
        data: { ok: true },
      };
    };

    await apiClient.get('/properties');

    expect(capturedWithCredentials).toBe(true);
    expect(capturedAuthHeader).toBe('Bearer in-memory-jwt-999');
  });

  it('deduplica peticiones 401 concurrentes en una sola llamada POST /account/refresh y reintenta ambas', async () => {
    setAccessToken('expired-jwt-1');

    let refreshCallCount = 0;
    const tokenRefreshedEvents: AuthResponse[] = [];
    const onRefreshed = (ev: Event) => {
      tokenRefreshedEvents.push((ev as CustomEvent<AuthResponse>).detail);
    };
    window.addEventListener('auth:token-refreshed', onRefreshed);

    let resolveRefreshGate!: () => void;
    const refreshGate = new Promise<void>((resolve) => {
      resolveRefreshGate = resolve;
    });

    const mockAdapter = async (config: InternalAxiosRequestConfig): Promise<AxiosResponse> => {
      const url = config.url ?? '';

      if (url.includes('/account/refresh')) {
        refreshCallCount += 1;
        expect(config.withCredentials).toBe(true);
        await refreshGate;
        return {
          status: 200,
          statusText: 'OK',
          headers: {},
          config,
          data: buildAuthResponse({ jwToken: 'fresh-jwt-2' }),
        };
      }

      const authHeader = readAuthHeader(config);
      if (authHeader !== 'Bearer fresh-jwt-2') {
        throw buildAxiosError(401, config);
      }

      return {
        status: 200,
        statusText: 'OK',
        headers: {},
        config,
        data: { endpoint: url, ok: true },
      };
    };

    apiClient.defaults.adapter = mockAdapter;
    axios.defaults.adapter = mockAdapter;

    try {
      const pendingRequests = Promise.all([
        apiClient.get('/properties'),
        apiClient.get('/offers'),
      ]);

      // Permite que ambas peticiones fallen con 401 y entren al interceptor antes de resolver el refresh
      await new Promise((r) => setTimeout(r, 15));
      resolveRefreshGate();

      const [resProps, resOffers] = await pendingRequests;

      expect(refreshCallCount).toBe(1);
      expect(getAccessToken()).toBe('fresh-jwt-2');
      expect(tokenRefreshedEvents).toHaveLength(1);
      expect(tokenRefreshedEvents[0].jwToken).toBe('fresh-jwt-2');
      expect(resProps.data).toEqual({ endpoint: '/properties', ok: true });
      expect(resOffers.data).toEqual({ endpoint: '/offers', ok: true });
    } finally {
      window.removeEventListener('auth:token-refreshed', onRefreshed);
    }
  });

  it('limpia el token en memoria y despacha auth:logout cuando POST /account/refresh falla', async () => {
    setAccessToken('expired-jwt-1');
    const logoutSpy = vi.fn();
    window.addEventListener('auth:logout', logoutSpy);

    const mockAdapter = async (config: InternalAxiosRequestConfig): Promise<AxiosResponse> => {
      throw buildAxiosError(401, config);
    };

    apiClient.defaults.adapter = mockAdapter;
    axios.defaults.adapter = mockAdapter;

    try {
      await expect(apiClient.get('/properties')).rejects.toBeDefined();
      expect(getAccessToken()).toBeNull();
      expect(logoutSpy).toHaveBeenCalledTimes(1);
    } finally {
      window.removeEventListener('auth:logout', logoutSpy);
    }
  });

  it('no dispara refresh en bucle si el 401 proviene de /account/authenticate, /account/refresh o /account/revoke', async () => {
    let refreshCount = 0;

    const mockAdapter = async (config: InternalAxiosRequestConfig): Promise<AxiosResponse> => {
      if ((config.url ?? '').includes('/account/refresh')) {
        refreshCount += 1;
      }
      throw buildAxiosError(401, config);
    };

    apiClient.defaults.adapter = mockAdapter;
    axios.defaults.adapter = mockAdapter;

    await expect(apiClient.post('/account/authenticate', {})).rejects.toBeDefined();
    await expect(apiClient.post('/account/revoke', {})).rejects.toBeDefined();
    expect(refreshCount).toBe(0);

    await expect(apiClient.post('/account/refresh', {})).rejects.toBeDefined();
    expect(refreshCount).toBe(1);
  });

  it('authService expone refreshSession y revokeSession apuntando a /account/refresh y /account/revoke con cookies', async () => {
    const calls: Array<{ url?: string; method?: string; withCredentials?: boolean }> = [];
    const mockAdapter = async (config: InternalAxiosRequestConfig): Promise<AxiosResponse> => {
      calls.push({ url: config.url, method: config.method, withCredentials: config.withCredentials });
      return {
        status: 200,
        statusText: 'OK',
        headers: {},
        config,
        data: buildAuthResponse({ jwToken: 'service-refresh-jwt' }),
      };
    };

    apiClient.defaults.adapter = mockAdapter;
    axios.defaults.adapter = mockAdapter;

    const refreshed = await authService.refreshSession();
    await authService.revokeSession();

    expect(refreshed.jwToken).toBe('service-refresh-jwt');
    expect(calls.some((c) => c.url?.includes('/account/refresh') && c.withCredentials === true)).toBe(true);
    expect(calls.some((c) => c.url?.includes('/account/revoke') && c.withCredentials === true)).toBe(true);
  });
});
