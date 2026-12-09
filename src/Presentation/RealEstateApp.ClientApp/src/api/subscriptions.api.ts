import { apiClient } from './axiosClient';
import type { AgentSubscription, SubscriptionPlan, SubscriptionPlanInput } from '../types';
import {
  type ApiRecord,
  type ApiResponse,
  asOptionalString,
  asRecord,
  isGuidString,
  resolveOpaqueId,
} from './helpers';
import { adaptSubscriptionPlan } from './adapters';

export interface CurrencyRatesResponse {
  baseCurrency?: string;
  targetCurrency?: string;
  base?: string;
  target?: string;
  exchangeRate: number;
  rate?: number;
  formattedRate?: string;
}

export const subscriptionsService = {
  getPlans: async (): Promise<SubscriptionPlan[]> => {
    const res = await apiClient.get<ApiRecord[]>('/subscriptions/plans');
    return (res.data || []).map(adaptSubscriptionPlan);
  },

  getMySubscription: async (): Promise<AgentSubscription | null> => {
    const res = await apiClient.get<ApiRecord | null>('/subscriptions/my-subscription');
    const sub = asRecord(res.data);
    if (!sub) return null;
    const resolvedPlanId = resolveOpaqueId(sub.planPublicId, sub.subscriptionPlanId);
    const existingPlanId = typeof sub.subscriptionPlanId === 'string' || typeof sub.subscriptionPlanId === 'number'
      ? sub.subscriptionPlanId
      : '';
    return {
      ...(sub as unknown as AgentSubscription),
      subscriptionPlanId: resolvedPlanId || existingPlanId,
      planPublicId: asOptionalString(sub.planPublicId) ?? (isGuidString(resolvedPlanId) ? resolvedPlanId : undefined),
    };
  },

  upgrade: async (planPublicId: string, paymentMethodId?: string, idempotencyKey?: string): Promise<ApiResponse> => {
    const key =
      idempotencyKey ||
      (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function'
        ? crypto.randomUUID()
        : `sub-${Date.now()}-${Math.random().toString(36).slice(2, 10)}`);
    const res = await apiClient.post<ApiResponse>(
      '/subscriptions/upgrade',
      { planPublicId, paymentMethodId },
      { headers: { 'Idempotency-Key': key } },
    );
    return res.data;
  },

  updatePlanCommission: async (planPublicId: string, percentage: number): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/subscriptions/plans/${planPublicId}/commission`, { percentage });
    return res.data;
  },

  getAdminPlans: async (): Promise<SubscriptionPlan[]> => {
    const res = await apiClient.get<ApiRecord[]>('/subscriptions/admin/plans');
    return (res.data || []).map(adaptSubscriptionPlan);
  },

  getAdminPlan: async (planPublicId: string): Promise<SubscriptionPlan> => {
    const res = await apiClient.get<ApiRecord>(`/subscriptions/admin/plans/${planPublicId}`);
    return adaptSubscriptionPlan(res.data);
  },

  createPlan: async (model: SubscriptionPlanInput): Promise<SubscriptionPlan> => {
    const res = await apiClient.post<SubscriptionPlan>('/subscriptions/admin/plans', model);
    return res.data;
  },

  updatePlan: async (planPublicId: string, model: SubscriptionPlanInput): Promise<SubscriptionPlan> => {
    const res = await apiClient.put<SubscriptionPlan>(`/subscriptions/admin/plans/${planPublicId}`, model);
    return res.data;
  },

  setPlanActive: async (planPublicId: string, isActive: boolean): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/subscriptions/admin/plans/${planPublicId}/active`, { isActive });
    return res.data;
  },

  deletePlan: async (planPublicId: string): Promise<ApiResponse> => {
    const res = await apiClient.delete<ApiResponse>(`/subscriptions/admin/plans/${planPublicId}`);
    return res.data;
  },
};

export const currencyService = {
  getRates: async (): Promise<CurrencyRatesResponse> => {
    const res = await apiClient.get<CurrencyRatesResponse>('/currency/rates');
    return res.data;
  },
};
