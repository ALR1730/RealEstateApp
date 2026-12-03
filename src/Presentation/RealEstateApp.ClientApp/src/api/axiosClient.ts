import axios, { AxiosError, InternalAxiosRequestConfig } from 'axios';
import { AuthResponse } from '../types';
import { clearAccessToken, getAccessToken, setAccessToken } from './tokenStore';

const API_BASE_URL = import.meta.env.VITE_API_URL || '/api/v1';

interface RetryableRequestConfig extends InternalAxiosRequestConfig {
  _retry?: boolean;
}

export const apiClient = axios.create({
  baseURL: API_BASE_URL,
  withCredentials: true,
  headers: {
    'Content-Type': 'application/json',
  },
  paramsSerializer: {
    serialize: (params) => {
      const qs = new URLSearchParams();
      Object.entries(params || {}).forEach(([key, value]) => {
        if (Array.isArray(value)) {
          value.forEach((item) => qs.append(key, String(item)));
        } else if (value !== undefined && value !== null && value !== '') {
          qs.append(key, String(value));
        }
      });
      return qs.toString();
    },
  },
});

let refreshPromise: Promise<AuthResponse> | null = null;

function isAuthEndpoint(url?: string): boolean {
  if (!url) return false;
  return (
    url.includes('/account/authenticate') ||
    url.includes('/account/refresh') ||
    url.includes('/account/revoke')
  );
}

function clearLegacyStorageKeys(): void {
  try {
    localStorage.removeItem('realestate_jwt_token');
    localStorage.removeItem('realestate_user');
  } catch {
    // Ignore storage access errors in restricted environments
  }
}

async function executeRefreshSingleFlight(): Promise<AuthResponse> {
  if (!refreshPromise) {
    refreshPromise = apiClient
      .post<AuthResponse>('/account/refresh', {}, { withCredentials: true })
      .then((res) => {
        const authData = res.data;
        if (!authData || authData.hasError || !authData.jwToken) {
          throw new Error(authData?.error || 'Sesión expirada');
        }
        setAccessToken(authData.jwToken);
        window.dispatchEvent(new CustomEvent<AuthResponse>('auth:token-refreshed', { detail: authData }));
        return authData;
      })
      .finally(() => {
        refreshPromise = null;
      });
  }
  return refreshPromise;
}

apiClient.interceptors.request.use(
  (config) => {
    const token = getAccessToken();
    if (token && config.headers) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  },
  (error) => Promise.reject(error)
);

apiClient.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const originalRequest = error.config as RetryableRequestConfig | undefined;

    if (
      error.response &&
      error.response.status === 401 &&
      originalRequest &&
      !originalRequest._retry &&
      !isAuthEndpoint(originalRequest.url)
    ) {
      originalRequest._retry = true;
      try {
        const refreshed = await executeRefreshSingleFlight();
        if (originalRequest.headers) {
          originalRequest.headers.Authorization = `Bearer ${refreshed.jwToken}`;
        }
        return apiClient(originalRequest);
      } catch (refreshError) {
        clearAccessToken();
        clearLegacyStorageKeys();
        window.dispatchEvent(new Event('auth:logout'));
        return Promise.reject(refreshError);
      }
    }

    return Promise.reject(error);
  }
);
