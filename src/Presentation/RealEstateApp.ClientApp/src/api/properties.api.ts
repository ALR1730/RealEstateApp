import { apiClient } from './axiosClient';
import type {
  Favorite,
  Improvement,
  Municipality,
  OwnerPropertySummary,
  PagedResult,
  PriceHistory,
  Property,
  PropertyDocument,
  PropertyType,
  Province,
  SaleType,
  SavedSearch,
} from '../types';
import {
  type ApiRecord,
  type ApiResponse,
  asBoolean,
  asNumber,
  asRecord,
} from './helpers';
import {
  adaptDocument,
  adaptFavorite,
  adaptPagedProperties,
  adaptProperties,
  adaptProperty,
} from './adapters';

export const propertiesService = {
  getPaged: async (params?: Record<string, unknown>): Promise<PagedResult<Property>> => {
    const res = await apiClient.get<PagedResult<ApiRecord> | ApiRecord[]>('/properties', { params });
    return adaptPagedProperties(res.data);
  },

  getAll: async (params?: Record<string, unknown>): Promise<Property[]> => {
    const paged = await propertiesService.getPaged(params);
    return paged.items;
  },

  getById: async (publicId: string): Promise<Property> => {
    const res = await apiClient.get<ApiRecord>(`/properties/${publicId}`);
    return adaptProperty(res.data);
  },

  getByCode: async (code: string): Promise<Property> => {
    const res = await apiClient.get<ApiRecord>(`/properties/code/${code}`);
    return adaptProperty(res.data);
  },

  getMyProperties: async (): Promise<Property[]> => {
    const res = await apiClient.get<ApiRecord[]>('/properties/my-properties');
    return adaptProperties(res.data || []);
  },

  create: async (formData: FormData): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>('/properties', formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return res.data;
  },

  update: async (publicId: string, formData: FormData): Promise<ApiResponse> => {
    const res = await apiClient.put<ApiResponse>(`/properties/${publicId}`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return res.data;
  },

  delete: async (publicId: string): Promise<ApiResponse> => {
    const res = await apiClient.delete<ApiResponse>(`/properties/${publicId}`);
    return res.data;
  },

  toggleFeatured: async (publicId: string, durationDays: number = 30): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>(`/properties/${publicId}/toggle-featured?durationDays=${durationDays}`);
    return res.data;
  },

  reassign: async (publicId: string, newAgentId: string): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>(`/properties/${publicId}/reassign`, { newAgentId });
    return res.data;
  },

  getPriceHistory: async (propertyPublicId: string): Promise<PriceHistory[]> => {
    const res = await apiClient.get<PriceHistory[]>(`/properties/${propertyPublicId}/price-history`);
    return res.data || [];
  },
};

export const favoritesService = {
  getAll: async (): Promise<Favorite[]> => {
    const res = await apiClient.get<ApiRecord[]>('/favorites');
    return (res.data || []).map(adaptFavorite);
  },

  checkIsFavorite: async (propertyPublicId: string): Promise<boolean> => {
    const res = await apiClient.get<boolean>(`/favorites/check/${propertyPublicId}`);
    return res.data;
  },

  add: async (propertyPublicId: string): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>(`/favorites/${propertyPublicId}`);
    return res.data;
  },

  remove: async (propertyPublicId: string): Promise<ApiResponse> => {
    const res = await apiClient.delete<ApiResponse>(`/favorites/${propertyPublicId}`);
    return res.data;
  },
};

export const savedSearchesService = {
  getAll: async (): Promise<SavedSearch[]> => {
    const res = await apiClient.get<SavedSearch[]>('/savedsearches');
    return res.data || [];
  },

  save: async (data: ApiRecord): Promise<SavedSearch> => {
    const res = await apiClient.post<SavedSearch>('/savedsearches', data);
    return res.data;
  },

  toggleAlerts: async (id: number): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/savedsearches/${id}/toggle-alerts`);
    return res.data;
  },

  delete: async (id: number): Promise<ApiResponse> => {
    const res = await apiClient.delete<ApiResponse>(`/savedsearches/${id}`);
    return res.data;
  },
};

export const ownersService = {
  getMyProperties: async (): Promise<OwnerPropertySummary> => {
    const res = await apiClient.get<ApiRecord>('/owners/my-properties');
    const raw = asRecord(res.data);
    if (raw && Array.isArray(raw.properties)) {
      return {
        maxAllowed: asNumber(raw.maxAllowed, 2),
        currentCount: asNumber(raw.currentCount, raw.properties.length),
        canCreate: asBoolean(raw.canCreate),
        properties: adaptProperties(raw.properties),
      };
    }
    return res.data as unknown as OwnerPropertySummary;
  },

  createProperty: async (formData: FormData): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>('/owners/properties', formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return res.data;
  },

  getProperty: async (publicId: string): Promise<Property> => {
    const res = await apiClient.get<ApiRecord>(`/owners/properties/${publicId}`);
    return adaptProperty(res.data);
  },

  updateProperty: async (publicId: string, formData: FormData): Promise<ApiResponse> => {
    const res = await apiClient.put<ApiResponse>(`/owners/properties/${publicId}`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return res.data;
  },

  deleteProperty: async (publicId: string): Promise<ApiResponse> => {
    const res = await apiClient.delete<ApiResponse>(`/owners/properties/${publicId}`);
    return res.data;
  },
};

export const provincesService = {
  getAll: async (): Promise<Province[]> => {
    const res = await apiClient.get<Province[]>('/provinces');
    return res.data || [];
  },

  getMunicipalities: async (provinceId: number): Promise<Municipality[]> => {
    const res = await apiClient.get<Municipality[]>(`/provinces/${provinceId}/municipalities`);
    return res.data || [];
  },
};

export const catalogsService = {
  getPropertyTypes: async (): Promise<PropertyType[]> => {
    const res = await apiClient.get<PropertyType[]>('/propertytypes');
    return res.data || [];
  },

  createPropertyType: async (data: { name: string; description: string }): Promise<PropertyType> => {
    const res = await apiClient.post<PropertyType>('/propertytypes', data);
    return res.data;
  },

  updatePropertyType: async (id: number, data: { name: string; description: string }): Promise<PropertyType> => {
    const res = await apiClient.put<PropertyType>(`/propertytypes/${id}`, data);
    return res.data;
  },

  deletePropertyType: async (id: number): Promise<ApiResponse> => {
    const res = await apiClient.delete<ApiResponse>(`/propertytypes/${id}`);
    return res.data;
  },

  getSaleTypes: async (): Promise<SaleType[]> => {
    const res = await apiClient.get<SaleType[]>('/saletypes');
    return res.data || [];
  },

  createSaleType: async (data: { name: string; description: string }): Promise<SaleType> => {
    const res = await apiClient.post<SaleType>('/saletypes', data);
    return res.data;
  },

  updateSaleType: async (id: number, data: { name: string; description: string }): Promise<SaleType> => {
    const res = await apiClient.put<SaleType>(`/saletypes/${id}`, data);
    return res.data;
  },

  deleteSaleType: async (id: number): Promise<ApiResponse> => {
    const res = await apiClient.delete<ApiResponse>(`/saletypes/${id}`);
    return res.data;
  },

  getImprovements: async (): Promise<Improvement[]> => {
    const res = await apiClient.get<Improvement[]>('/improvements');
    return res.data || [];
  },

  createImprovement: async (data: { name: string; description: string }): Promise<Improvement> => {
    const res = await apiClient.post<Improvement>('/improvements', data);
    return res.data;
  },

  updateImprovement: async (id: number, data: { name: string; description: string }): Promise<Improvement> => {
    const res = await apiClient.put<Improvement>(`/improvements/${id}`, data);
    return res.data;
  },

  deleteImprovement: async (id: number): Promise<ApiResponse> => {
    const res = await apiClient.delete<ApiResponse>(`/improvements/${id}`);
    return res.data;
  },
};

export const documentsService = {
  upload: async (propertyPublicId: string, documentType: string, file: File): Promise<ApiResponse> => {
    const formData = new FormData();
    formData.append('propertyPublicId', propertyPublicId);
    formData.append('documentType', documentType);
    formData.append('file', file);
    const res = await apiClient.post<ApiResponse>('/documents', formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return res.data;
  },

  getByProperty: async (propertyPublicId: string): Promise<PropertyDocument[]> => {
    const res = await apiClient.get<ApiRecord[]>(`/documents/property/${propertyPublicId}`);
    return (res.data || []).map(adaptDocument);
  },

  getAll: async (): Promise<PropertyDocument[]> => {
    const res = await apiClient.get<ApiRecord[]>('/documents');
    return (res.data || []).map(adaptDocument);
  },

  getDownloadUrl: async (documentPublicId: string): Promise<string> => {
    const res = await apiClient.get<{ url: string }>(`/documents/${documentPublicId}/download-url`);
    return res.data.url;
  },

  remove: async (documentPublicId: string): Promise<ApiResponse> => {
    const res = await apiClient.delete<ApiResponse>(`/documents/${documentPublicId}`);
    return res.data;
  },
};
