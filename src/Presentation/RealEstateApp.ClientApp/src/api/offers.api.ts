import { apiClient } from './axiosClient';
import type { Commission, CommissionSummary, Offer } from '../types';
import type { ApiRecord, ApiResponse } from './helpers';
import { adaptCommission, adaptOffer } from './adapters';

export const offersService = {
  getMyOffers: async (): Promise<Offer[]> => {
    const res = await apiClient.get<ApiRecord[]>('/offers/my-offers');
    return (res.data || []).map(adaptOffer);
  },

  getReceivedOffers: async (): Promise<Offer[]> => {
    const res = await apiClient.get<ApiRecord[]>('/offers/received');
    return (res.data || []).map(adaptOffer);
  },

  makeOffer: async (data: { propertyId: string; amount: number; notes?: string }): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>('/offers', {
      propertyPublicId: data.propertyId,
      montoOfertado: data.amount,
      notes: data.notes,
    });
    return res.data;
  },

  acceptOffer: async (offerPublicId: string): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>(`/offers/${offerPublicId}/accept`);
    return res.data;
  },

  rejectOffer: async (offerPublicId: string): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>(`/offers/${offerPublicId}/reject`);
    return res.data;
  },

  counterOffer: async (offerPublicId: string, data: { amount: number; message?: string }): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>(`/offers/${offerPublicId}/counter-offer`, {
      counterAmount: data.amount,
      counterMessage: data.message,
    });
    return res.data;
  },

  acceptCounterOffer: async (offerPublicId: string): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>(`/offers/${offerPublicId}/accept-counter`);
    return res.data;
  },

  rejectCounterOffer: async (offerPublicId: string): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>(`/offers/${offerPublicId}/reject-counter`);
    return res.data;
  },
};

export const commissionsService = {
  getMyCommissions: async (): Promise<Commission[]> => {
    const res = await apiClient.get<ApiRecord[]>('/commissions/my-commissions');
    return (res.data || []).map(adaptCommission);
  },

  getMySummary: async (): Promise<CommissionSummary> => {
    const res = await apiClient.get<CommissionSummary>('/commissions/my-commissions/summary');
    return res.data;
  },

  getAll: async (): Promise<Commission[]> => {
    const res = await apiClient.get<ApiRecord[]>('/commissions');
    return (res.data || []).map(adaptCommission);
  },

  markAsPaid: async (commissionPublicId: string): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/commissions/${commissionPublicId}/pay`);
    return res.data;
  },
};
