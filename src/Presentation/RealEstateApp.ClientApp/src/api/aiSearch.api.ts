import { apiClient } from './axiosClient';
import type {
  AiSearchInterpretation,
  AiSearchSuggestions,
  BuyAbilityRequest,
  BuyAbilityResult,
  CreateLeadPayload,
  Lead,
  LeadPipelineStats,
  MortgageSimulationResult,
  UpdateLeadPayload,
  ValuationResult,
} from '../types';
import { type ApiRecord, isGuidString } from './helpers';
import { adaptLead, adaptProperties, adaptValuation } from './adapters';

export const simulatorService = {
  calculate: async (params: { propertyPrice: number; downPayment: number; annualRate?: number; termInYears?: number }): Promise<MortgageSimulationResult> => {
    const res = await apiClient.post<MortgageSimulationResult>('/simulator/calculate', {
      propertyPrice: params.propertyPrice,
      downPayment: params.downPayment,
      annualRate: params.annualRate ?? 11.5,
      termInYears: params.termInYears ?? 20,
    });
    return res.data;
  },
};

export const avmService = {
  calculate: async (propertyPublicId: string, searchRadiusKm?: number): Promise<ValuationResult> => {
    const res = await apiClient.get<ApiRecord>(`/valuation/properties/${propertyPublicId}/valuation`, {
      params: { searchRadiusKm: searchRadiusKm ?? 5 },
    });
    return adaptValuation(res.data);
  },

  getLast: async (propertyPublicId: string): Promise<ValuationResult | null> => {
    const res = await apiClient.get<ApiRecord | null>(`/valuation/properties/${propertyPublicId}/valuation/last`);
    return res.data ? adaptValuation(res.data) : null;
  },
};

export const leadPipelineService = {
  getAll: async (): Promise<Lead[]> => {
    const res = await apiClient.get<ApiRecord[]>('/leads');
    return (res.data || []).map(adaptLead);
  },

  getByStage: async (stage: string): Promise<Lead[]> => {
    const res = await apiClient.get<ApiRecord[]>(`/leads/stage/${encodeURIComponent(stage)}`);
    return (res.data || []).map(adaptLead);
  },

  getStats: async (): Promise<LeadPipelineStats> => {
    const res = await apiClient.get<LeadPipelineStats>('/leads/stats');
    const data = res.data;
    if (data && Array.isArray(data.leadsNeedingFollowUp)) {
      data.leadsNeedingFollowUp = data.leadsNeedingFollowUp.map(adaptLead);
    }
    return data;
  },

  getById: async (publicId: string): Promise<Lead> => {
    const res = await apiClient.get<ApiRecord>(`/leads/${publicId}`);
    return adaptLead(res.data);
  },

  create: async (payload: CreateLeadPayload): Promise<Lead> => {
    const body = {
      ...payload,
      propertyPublicId: payload.propertyPublicId ?? (isGuidString(payload.propertyId) ? payload.propertyId : undefined),
    };
    const res = await apiClient.post<ApiRecord>('/leads', body);
    return adaptLead(res.data);
  },

  update: async (publicId: string, payload: UpdateLeadPayload): Promise<Lead> => {
    const body = {
      ...payload,
      propertyPublicId: payload.propertyPublicId ?? (isGuidString(payload.propertyId) ? payload.propertyId : undefined),
    };
    const res = await apiClient.put<ApiRecord>(`/leads/${publicId}`, body);
    return adaptLead(res.data);
  },

  moveToStage: async (publicId: string, stage: string): Promise<Lead> => {
    const res = await apiClient.patch<ApiRecord>(`/leads/${publicId}/stage`, { stage });
    return adaptLead(res.data);
  },

  updateSortOrder: async (publicId: string, sortOrder: number): Promise<Lead> => {
    const res = await apiClient.patch<ApiRecord>(`/leads/${publicId}/sort-order`, { sortOrder });
    return adaptLead(res.data);
  },

  remove: async (publicId: string): Promise<void> => {
    await apiClient.delete(`/leads/${publicId}`);
  },
};

export const buyAbilityService = {
  evaluate: async (payload: BuyAbilityRequest): Promise<BuyAbilityResult> => {
    const res = await apiClient.post<BuyAbilityResult>('/buyability/evaluate', payload);
    return res.data;
  },

  getLast: async (): Promise<BuyAbilityResult | null> => {
    const res = await apiClient.get<BuyAbilityResult>('/buyability/last');
    return res.data || null;
  },
};

export const aiSearchService = {
  searchByAi: async (query: string): Promise<AiSearchInterpretation> => {
    const res = await apiClient.post<AiSearchInterpretation>('/aisearch/query', { query });
    if (res.data && Array.isArray(res.data.properties)) {
      res.data.properties = adaptProperties(res.data.properties);
    }
    return res.data;
  },

  interpret: async (query: string): Promise<AiSearchInterpretation> => {
    const res = await apiClient.post<AiSearchInterpretation>('/aisearch/interpret', { query });
    return res.data;
  },

  getSuggestions: async (lang?: string): Promise<string[]> => {
    const url = lang ? `/aisearch/suggestions?lang=${encodeURIComponent(lang)}` : '/aisearch/suggestions';
    const res = await apiClient.get<AiSearchSuggestions>(url);
    return res.data?.suggestions || [];
  },
};
