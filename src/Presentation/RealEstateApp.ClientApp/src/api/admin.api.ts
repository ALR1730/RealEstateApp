import { apiClient } from './axiosClient';
import type {
  AgentVerification,
  DashboardKPIs,
  Property,
  Review,
  ReviewSummary,
  User,
} from '../types';
import { type ApiRecord, type ApiResponse, isGuidString } from './helpers';
import { adaptVerification } from './adapters';

export interface PublicAgentProfile extends User {
  bio?: string;
  activePropertiesCount?: number;
  soldPropertiesCount?: number;
  averageRating?: number;
  reviewCount?: number;
  properties?: Property[];
}

export const verificationsService = {
  getAll: async (): Promise<AgentVerification[]> => {
    const res = await apiClient.get<ApiRecord[]>('/verifications');
    return (res.data || [])
      .map((item) => adaptVerification(item))
      .filter((item): item is AgentVerification => item !== null);
  },

  getMyStatus: async (): Promise<AgentVerification | null> => {
    const res = await apiClient.get<ApiRecord | null>('/verifications/my-status');
    return adaptVerification(res.data);
  },

  submit: async (formData: FormData): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>('/verifications/submit', formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return res.data;
  },

  approve: async (publicId: string): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>(`/verifications/${publicId}/approve`);
    return res.data;
  },

  reject: async (publicId: string, reason: string): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>(`/verifications/${publicId}/reject`, { reason });
    return res.data;
  },
};

export const agentsService = {
  getPublicAgents: async (): Promise<PublicAgentProfile[]> => {
    const res = await apiClient.get<PublicAgentProfile[]>('/agents');
    return res.data || [];
  },

  getPublicAgentById: async (id: string): Promise<PublicAgentProfile | null> => {
    const res = await apiClient.get<PublicAgentProfile | null>(`/agents/${id}`);
    return res.data;
  },
};

export const adminService = {
  getDashboardKPIs: async (): Promise<DashboardKPIs> => {
    const res = await apiClient.get<DashboardKPIs>('/admin/dashboard-kpis');
    return res.data;
  },

  getAgents: async (): Promise<User[]> => {
    const res = await apiClient.get<User[]>('/admin/agents');
    return res.data || [];
  },

  toggleAgentStatus: async (agentId: string, isActive: boolean): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/admin/agents/${agentId}/toggle-status`, isActive, {
      headers: { 'Content-Type': 'application/json' },
    });
    return res.data;
  },

  reassignProperties: async (sourceAgentId: string, targetAgentId: string): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>('/admin/agents/reassign-properties', null, {
      params: { sourceAgentId, targetAgentId },
    });
    return res.data;
  },

  deleteAgent: async (agentId: string): Promise<ApiResponse> => {
    const res = await apiClient.delete<ApiResponse>(`/admin/agents/${agentId}`);
    return res.data;
  },

  getAdmins: async (): Promise<User[]> => {
    const res = await apiClient.get<User[]>('/admin/admins');
    return res.data || [];
  },

  toggleAdminStatus: async (userId: string, isActive: boolean): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/admin/admins/${userId}/toggle-status`, isActive, {
      headers: { 'Content-Type': 'application/json' },
    });
    return res.data;
  },

  getDevelopers: async (): Promise<User[]> => {
    const res = await apiClient.get<User[]>('/admin/developers');
    return res.data || [];
  },

  toggleDeveloperStatus: async (userId: string, isActive: boolean): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/admin/developers/${userId}/toggle-status`, isActive, {
      headers: { 'Content-Type': 'application/json' },
    });
    return res.data;
  },

  createDeveloper: async (data: ApiRecord): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>('/admin/developers', data);
    return res.data;
  },

  updateDeveloper: async (userId: string, data: ApiRecord): Promise<ApiResponse> => {
    const res = await apiClient.put<ApiResponse>(`/admin/developers/${userId}`, data);
    return res.data;
  },

  createAdmin: async (data: ApiRecord): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>('/admin/admins', data);
    return res.data;
  },
};

export const reviewsService = {
  getByAgent: async (agentId: string): Promise<Review[]> => {
    const res = await apiClient.get<Review[]>(`/reviews/agent/${agentId}`);
    return res.data || [];
  },

  getSummary: async (agentId: string): Promise<ReviewSummary> => {
    const res = await apiClient.get<ReviewSummary>(`/reviews/agent/${agentId}/summary`);
    return res.data;
  },

  canReview: async (agentId: string, propertyPublicId: string): Promise<boolean> => {
    const params = isGuidString(propertyPublicId)
      ? { agentId, propertyPublicId }
      : { agentId, propertyId: propertyPublicId };
    const res = await apiClient.get<boolean>('/reviews/can-review', { params });
    return res.data;
  },

  hasReviewed: async (agentId: string, propertyPublicId: string): Promise<boolean> => {
    const params = isGuidString(propertyPublicId)
      ? { agentId, propertyPublicId }
      : { agentId, propertyId: propertyPublicId };
    const res = await apiClient.get<boolean>('/reviews/has-reviewed', { params });
    return res.data;
  },

  create: async (data: { agentId: string; propertyId: string; rating: number; comment?: string }): Promise<ApiResponse> => {
    const payload = isGuidString(data.propertyId)
      ? { agentId: data.agentId, propertyPublicId: data.propertyId, rating: data.rating, comment: data.comment }
      : data;
    const res = await apiClient.post<ApiResponse>('/reviews', payload);
    return res.data;
  },

  getAll: async (): Promise<Review[]> => {
    const res = await apiClient.get<Review[]>('/reviews');
    return res.data || [];
  },
};
