import { apiClient } from './axiosClient';
import type { AuthResponse, User } from '../types';
import type { ApiRecord, ApiResponse } from './helpers';

export interface ActivityItem {
  id?: number;
  description: string;
  timestamp: string;
  type?: string;
}

export const authService = {
  login: async (email: string, password: string): Promise<AuthResponse> => {
    const res = await apiClient.post<AuthResponse>('/account/authenticate', { email, password }, { withCredentials: true });
    return res.data;
  },

  refreshSession: async (): Promise<AuthResponse> => {
    const res = await apiClient.post<AuthResponse>('/account/refresh', {}, { withCredentials: true });
    return res.data;
  },

  revokeSession: async (): Promise<void> => {
    await apiClient.post('/account/revoke', {}, { withCredentials: true });
  },

  registerClient: async (data: ApiRecord): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>('/account/register-client', data);
    return res.data;
  },

  registerAgent: async (data: ApiRecord): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>('/account/register-agent', data);
    return res.data;
  },

  confirmEmail: async (userId: string, token: string): Promise<ApiResponse> => {
    const res = await apiClient.get<ApiResponse>('/account/confirm-email', {
      params: { userId, token },
    });
    return res.data;
  },

  getProfile: async (): Promise<Partial<User>> => {
    const res = await apiClient.get<Partial<User>>('/account/profile');
    return res.data;
  },

  updateProfile: async (formData: FormData): Promise<ApiResponse> => {
    const res = await apiClient.put<ApiResponse>('/account/profile', formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return res.data;
  },

  changePassword: async (data: ApiRecord): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>('/account/change-password', data);
    return res.data;
  },

  forgotPassword: async (email: string): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>('/account/forgot-password', { email });
    return res.data;
  },

  resetPassword: async (data: ApiRecord): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>('/account/reset-password', data);
    return res.data;
  },

  getActivity: async (): Promise<ActivityItem[]> => {
    const res = await apiClient.get<ActivityItem[]>('/account/activity');
    return res.data || [];
  },
};
