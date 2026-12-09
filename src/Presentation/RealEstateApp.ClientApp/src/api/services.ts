import { apiClient } from './axiosClient';
import {
  AuthResponse,
  PagedResult,
  Property,
  PropertyImage,
  Improvement,
  Favorite,
  Offer,
  Appointment,
  ChatMessage,
  SavedSearch,
  PropertyType,
  SaleType,
  DashboardKPIs,
  MortgageSimulationResult,
  User,
  PriceHistory,
  ValuationResult,
  ComparableProperty,
  Lead,
  LeadPipelineStats,
  CreateLeadPayload,
  UpdateLeadPayload,
  BuyAbilityResult,
  BuyAbilityRequest,
  Review,
  ReviewSummary,
  Commission,
  CommissionSummary,
  PropertyDocument,
  AgentVerification,
  AgentSubscription,
  SubscriptionPlan,
  SubscriptionPlanInput,
  Province,
  Municipality,
  OwnerPropertySummary,
  AiSearchInterpretation,
  AiSearchSuggestions
} from '../types';

export type ApiRecord = Record<string, unknown>;

export interface ApiResponse {
  hasError?: boolean;
  error?: string;
  message?: string;
  success?: boolean;
  [key: string]: unknown;
}

export interface CurrencyRatesResponse {
  baseCurrency?: string;
  targetCurrency?: string;
  base?: string;
  target?: string;
  exchangeRate: number;
  rate?: number;
  formattedRate?: string;
}

export interface ActivityItem {
  id?: number;
  description: string;
  timestamp: string;
  type?: string;
}

export interface PublicAgentProfile extends User {
  bio?: string;
  activePropertiesCount?: number;
  soldPropertiesCount?: number;
  averageRating?: number;
  reviewCount?: number;
  properties?: Property[];
}

function asRecord(value: unknown): ApiRecord | null {
  return value !== null && typeof value === 'object' && !Array.isArray(value)
    ? (value as ApiRecord)
    : null;
}

function asArray(value: unknown): unknown[] {
  return Array.isArray(value) ? value : [];
}

function asString(value: unknown, fallback = ''): string {
  return typeof value === 'string' ? value : fallback;
}

function asOptionalString(value: unknown): string | undefined {
  return typeof value === 'string' ? value : undefined;
}

function asNumber(value: unknown, fallback = 0): number {
  return typeof value === 'number' && !Number.isNaN(value) ? value : fallback;
}

function asOptionalNumber(value: unknown): number | undefined {
  return typeof value === 'number' && !Number.isNaN(value) ? value : undefined;
}

function asBoolean(value: unknown, fallback = false): boolean {
  return typeof value === 'boolean' ? value : fallback;
}

function combineDateAndTime(date: string, timeSlot: string): string {
  if (!date) return date;
  const timeMatch = timeSlot.match(/^(\d{1,2}):(\d{2})\s*([AP]M)/i);
  if (!timeMatch) {
    return date;
  }
  let hours = parseInt(timeMatch[1], 10);
  const minutes = parseInt(timeMatch[2], 10);
  const ampm = timeMatch[3].toUpperCase();
  if (ampm === 'PM' && hours !== 12) hours += 12;
  if (ampm === 'AM' && hours === 12) hours = 0;
  const iso = `${date}T${String(hours).padStart(2, '0')}:${String(minutes).padStart(2, '0')}:00`;
  return new Date(iso).toISOString();
}

// ==================== AUTH SERVICE ====================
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
      headers: { 'Content-Type': 'multipart/form-data' }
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
  }
};

const GUID_REGEX = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

function resolveOpaqueId(primary?: unknown, fallback?: unknown): string {
  if (typeof primary === 'string' && primary.trim().length > 0) return primary.trim();
  if (typeof fallback === 'string' && fallback.trim().length > 0) return fallback.trim();
  if (typeof fallback === 'number' && !Number.isNaN(fallback)) return String(fallback);
  return '';
}

function isGuidString(value: unknown): value is string {
  return typeof value === 'string' && GUID_REGEX.test(value.trim());
}

// ==================== PROPERTY ADAPTER ====================
export function adaptProperty(p: unknown): Property {
  const raw = asRecord(p);
  if (!raw) return p as Property;

  const resolvedId = resolveOpaqueId(raw.publicId, raw.id);

  let normalizedStatus = asString(raw.status, 'Available');
  if (normalizedStatus === 'Disponible' || normalizedStatus === 'Available') {
    normalizedStatus = 'Available';
  } else if (normalizedStatus === 'Reservada' || normalizedStatus === 'Reserved') {
    normalizedStatus = 'Reserved';
  } else if (normalizedStatus === 'Vendida' || normalizedStatus === 'Sold') {
    normalizedStatus = 'Sold';
  }

  const images: PropertyImage[] = asArray(raw.images).map((img, index): PropertyImage => {
    if (typeof img === 'string') {
      return { id: index + 1, propertyId: resolvedId, imageUrl: img, isMain: index === 0 };
    }
    const imgObj = asRecord(img);
    if (imgObj) {
      return {
        id: asNumber(imgObj.id, index + 1),
        propertyId: resolveOpaqueId(imgObj.propertyPublicId, imgObj.propertyId ?? resolvedId),
        imageUrl: asString(imgObj.imageUrl, asString(imgObj.url)),
        isMain: typeof imgObj.isMain === 'boolean' ? imgObj.isMain : index === 0,
      };
    }
    return img as PropertyImage;
  });

  const improvements: Improvement[] = asArray(raw.improvements).map((imp, index): Improvement => {
    if (typeof imp === 'string') {
      return { id: index + 1, name: imp };
    }
    return imp as Improvement;
  });

  const bedrooms = asOptionalNumber(raw.bedrooms) ?? asNumber(raw.rooms);
  const rooms = asOptionalNumber(raw.rooms) ?? bedrooms;
  const landSizeMeters = asOptionalNumber(raw.landSizeMeters) ?? asNumber(raw.sizeInMeters);
  const sizeInMeters = asOptionalNumber(raw.sizeInMeters) ?? landSizeMeters;
  const videoTourUrl = asOptionalString(raw.videoTourUrl) ?? asString(raw.videoUrl);
  const videoUrl = asOptionalString(raw.videoUrl) ?? videoTourUrl;
  const virtualTour360Url = asOptionalString(raw.virtualTour360Url) ?? asString(raw.tour360Url);
  const tour360Url = asOptionalString(raw.tour360Url) ?? virtualTour360Url;

  return {
    ...(raw as unknown as Property),
    id: resolvedId,
    publicId: asOptionalString(raw.publicId) ?? (resolvedId || undefined),
    status: normalizedStatus,
    bedrooms,
    rooms,
    landSizeMeters,
    sizeInMeters,
    videoTourUrl,
    videoUrl,
    virtualTour360Url,
    tour360Url,
    images,
    improvements,
  };
}

export function adaptProperties(props: unknown[]): Property[] {
  if (!Array.isArray(props)) return [];
  return props.map(adaptProperty);
}

export function adaptPagedProperties(payload: unknown): PagedResult<Property> {
  if (Array.isArray(payload)) {
    const items = adaptProperties(payload);
    return {
      items,
      page: 1,
      pageSize: items.length || 20,
      totalCount: items.length,
      totalPages: items.length > 0 ? 1 : 0,
      hasPreviousPage: false,
      hasNextPage: false,
    };
  }

  const raw = asRecord(payload);
  if (raw) {
    const items = adaptProperties(asArray(raw.items));
    const page = typeof raw.page === 'number' && raw.page >= 1 ? raw.page : 1;
    const pageSize = typeof raw.pageSize === 'number' && raw.pageSize >= 1 ? raw.pageSize : 20;
    const totalCount = typeof raw.totalCount === 'number' && raw.totalCount >= 0 ? raw.totalCount : items.length;
    const totalPages = typeof raw.totalPages === 'number'
      ? raw.totalPages
      : (totalCount > 0 ? Math.ceil(totalCount / pageSize) : 0);

    return {
      items,
      page,
      pageSize,
      totalCount,
      totalPages,
      hasPreviousPage: typeof raw.hasPreviousPage === 'boolean' ? raw.hasPreviousPage : page > 1,
      hasNextPage: typeof raw.hasNextPage === 'boolean' ? raw.hasNextPage : page < totalPages,
    };
  }

  return {
    items: [],
    page: 1,
    pageSize: 20,
    totalCount: 0,
    totalPages: 0,
    hasPreviousPage: false,
    hasNextPage: false,
  };
}

export function adaptVerification(v: null | undefined): null;
export function adaptVerification(v: ApiRecord): AgentVerification;
export function adaptVerification(v: unknown): AgentVerification | null;
export function adaptVerification(v: unknown): AgentVerification | null {
  const raw = asRecord(v);
  if (!raw) return null;
  const resolvedId = resolveOpaqueId(raw.publicId, raw.id);
  let status = asString(raw.status, 'Pending');
  if (status === 'Pendiente' || status === 'Pending') status = 'Pending';
  else if (status === 'Aprobado' || status === 'Approved') status = 'Approved';
  else if (status === 'Rechazado' || status === 'Rejected') status = 'Rejected';
  return {
    ...(raw as unknown as AgentVerification),
    id: resolvedId,
    publicId: asOptionalString(raw.publicId) ?? (resolvedId || undefined),
    status: status as AgentVerification['status'],
  };
}

function adaptOffer(o: unknown): Offer {
  const raw = asRecord(o);
  if (!raw) return o as Offer;
  const id = resolveOpaqueId(raw.publicId, raw.id);
  const propertyId = resolveOpaqueId(raw.propertyPublicId, raw.propertyId);
  return {
    ...(raw as unknown as Offer),
    id,
    publicId: asOptionalString(raw.publicId) ?? (id || undefined),
    propertyId,
    propertyPublicId: asOptionalString(raw.propertyPublicId) ?? (propertyId || undefined),
    clientId: asOptionalString(raw.clientId) ?? asString(raw.clienteId),
    clientName: asOptionalString(raw.clientName) ?? asOptionalString(raw.clienteName),
    amount: asOptionalNumber(raw.amount) ?? asNumber(raw.montoOfertado),
    created: asOptionalString(raw.created) ?? asOptionalString(raw.fechaOferta),
  };
}

function adaptAppointment(a: unknown): Appointment {
  const raw = asRecord(a);
  if (!raw) return a as Appointment;
  const id = resolveOpaqueId(raw.publicId, raw.id);
  const propertyId = resolveOpaqueId(raw.propertyPublicId, raw.propertyId);
  return {
    ...(raw as unknown as Appointment),
    id,
    publicId: asOptionalString(raw.publicId) ?? (id || undefined),
    propertyId,
    propertyPublicId: asOptionalString(raw.propertyPublicId) ?? (propertyId || undefined),
    clientId: asOptionalString(raw.clientId) ?? asString(raw.clienteId),
    clientName: asOptionalString(raw.clientName) ?? asOptionalString(raw.clienteName),
    date: asOptionalString(raw.date) ?? asString(raw.appointmentDate),
    clientNotes: asOptionalString(raw.clientNotes) ?? asOptionalString(raw.notes),
  };
}

function adaptDocument(d: unknown): PropertyDocument {
  const raw = asRecord(d);
  if (!raw) return d as PropertyDocument;
  const id = resolveOpaqueId(raw.publicId, raw.id);
  const propertyId = resolveOpaqueId(raw.propertyPublicId, raw.propertyId);
  return {
    ...(raw as unknown as PropertyDocument),
    id,
    publicId: asOptionalString(raw.publicId) ?? (id || undefined),
    propertyId,
    propertyPublicId: asOptionalString(raw.propertyPublicId) ?? (propertyId || undefined),
  };
}

function adaptCommission(c: unknown): Commission {
  const raw = asRecord(c);
  if (!raw) return c as Commission;
  const id = resolveOpaqueId(raw.publicId, raw.id);
  const propertyId = resolveOpaqueId(raw.propertyPublicId, raw.propertyId);
  const offerId = resolveOpaqueId(raw.offerPublicId, raw.offerId);
  return {
    ...(raw as unknown as Commission),
    id,
    publicId: asOptionalString(raw.publicId) ?? (id || undefined),
    propertyId,
    propertyPublicId: asOptionalString(raw.propertyPublicId) ?? (propertyId || undefined),
    offerId,
    offerPublicId: asOptionalString(raw.offerPublicId) ?? (offerId || undefined),
  };
}

function adaptLead(l: unknown): Lead {
  const raw = asRecord(l);
  if (!raw) return l as Lead;
  const id = resolveOpaqueId(raw.publicId, raw.id);
  const propertyId = resolveOpaqueId(raw.propertyPublicId, raw.propertyId) || undefined;
  return {
    ...(raw as unknown as Lead),
    id,
    publicId: asOptionalString(raw.publicId) ?? (id || undefined),
    propertyId,
    propertyPublicId: asOptionalString(raw.propertyPublicId) ?? propertyId,
  };
}

function adaptSubscriptionPlan(p: unknown): SubscriptionPlan {
  const raw = asRecord(p);
  if (!raw) return p as SubscriptionPlan;
  const id = resolveOpaqueId(raw.publicId, raw.id);
  return {
    ...(raw as unknown as SubscriptionPlan),
    id,
    publicId: asOptionalString(raw.publicId) ?? (id || undefined),
  };
}

function adaptFavorite(f: unknown): Favorite {
  const raw = asRecord(f);
  if (!raw) return f as Favorite;
  const id = resolveOpaqueId(raw.publicId, raw.id);
  const propertyId = resolveOpaqueId(raw.propertyPublicId, raw.propertyId);
  return {
    ...(raw as unknown as Favorite),
    id: id || undefined,
    publicId: asOptionalString(raw.publicId) ?? (id || undefined),
    propertyId,
    propertyPublicId: asOptionalString(raw.propertyPublicId) ?? (propertyId || undefined),
  };
}

function adaptValuation(v: unknown): ValuationResult {
  const raw = asRecord(v);
  if (!raw) return v as ValuationResult;
  const propertyId = resolveOpaqueId(raw.propertyPublicId, raw.propertyId);
  const comparables = asArray(raw.comparables).map((c): ComparableProperty => {
    const comp = asRecord(c);
    if (!comp) return c as ComparableProperty;
    const comparableId = resolveOpaqueId(comp.propertyPublicId, comp.propertyId);
    return {
      ...(comp as unknown as ComparableProperty),
      propertyId: comparableId,
      propertyPublicId: asOptionalString(comp.propertyPublicId) ?? (comparableId || undefined),
    };
  });

  return {
    ...(raw as unknown as ValuationResult),
    propertyId,
    propertyPublicId: asOptionalString(raw.propertyPublicId) ?? (propertyId || undefined),
    comparables,
  };
}

// ==================== PROPERTIES SERVICE ====================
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
      headers: { 'Content-Type': 'multipart/form-data' }
    });
    return res.data;
  },

  update: async (publicId: string, formData: FormData): Promise<ApiResponse> => {
    const res = await apiClient.put<ApiResponse>(`/properties/${publicId}`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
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
  }
};

// ==================== OFFERS SERVICE ====================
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
  }
};

// ==================== APPOINTMENTS SERVICE ====================
export const appointmentsService = {
  getMyAppointments: async (): Promise<Appointment[]> => {
    const res = await apiClient.get<ApiRecord[]>('/appointments/my-appointments');
    return (res.data || []).map(adaptAppointment);
  },

  requestAppointment: async (data: { propertyId: string; date: string; timeSlot: string; clientNotes?: string }): Promise<Appointment> => {
    const appointmentDate = combineDateAndTime(data.date, data.timeSlot);
    const res = await apiClient.post<ApiRecord>('/appointments', {
      propertyPublicId: data.propertyId,
      appointmentDate,
      comments: data.clientNotes ?? '',
    });
    return adaptAppointment(res.data);
  },

  confirmAppointment: async (publicId: string, notes?: string): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/appointments/${publicId}/confirm`, notes || null, {
      headers: { 'Content-Type': 'application/json' }
    });
    return res.data;
  },

  cancelAppointment: async (publicId: string, reason?: string): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/appointments/${publicId}/cancel`, reason || null, {
      headers: { 'Content-Type': 'application/json' }
    });
    return res.data;
  },

  completeAppointment: async (publicId: string, notes?: string): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/appointments/${publicId}/complete`, notes || null, {
      headers: { 'Content-Type': 'application/json' }
    });
    return res.data;
  }
};

// ==================== FAVORITES SERVICE ====================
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
  }
};

// ==================== SAVED SEARCHES SERVICE ====================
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
  }
};

// ==================== CHATS SERVICE ====================
export const chatsService = {
  getConversations: async (): Promise<ChatMessage[]> => {
    const res = await apiClient.get<ChatMessage[]>('/chats/conversations');
    return res.data || [];
  },

  getThread: async (clientId: string, agentId: string, propertyId?: number | string): Promise<ChatMessage[]> => {
    const params = isGuidString(propertyId)
      ? { clientId, agentId, propertyPublicId: propertyId }
      : { clientId, agentId, propertyId };
    const res = await apiClient.get<ChatMessage[]>('/chats/thread', { params });
    return res.data || [];
  },

  sendMessage: async (data: { propertyId?: number | string; recipientId: string; messageContent: string }): Promise<ApiResponse> => {
    const payload = isGuidString(data.propertyId)
      ? { propertyPublicId: data.propertyId, recipientId: data.recipientId, messageContent: data.messageContent }
      : data;
    const res = await apiClient.post<ApiResponse>('/chats/send', payload);
    return res.data;
  }
};

// ==================== VERIFICATIONS (KYC) SERVICE ====================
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
      headers: { 'Content-Type': 'multipart/form-data' }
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
  }
};

// ==================== SUBSCRIPTIONS SERVICE ====================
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
      { headers: { 'Idempotency-Key': key } }
    );
    return res.data;
  },

  updatePlanCommission: async (planPublicId: string, percentage: number): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/subscriptions/plans/${planPublicId}/commission`, { percentage });
    return res.data;
  },

  // ==================== Administración de planes (CRUD) ====================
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
  }
};

// ==================== OWNERS SERVICE ====================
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
      headers: { 'Content-Type': 'multipart/form-data' }
    });
    return res.data;
  },

  getProperty: async (publicId: string): Promise<Property> => {
    const res = await apiClient.get<ApiRecord>(`/owners/properties/${publicId}`);
    return adaptProperty(res.data);
  },

  updateProperty: async (publicId: string, formData: FormData): Promise<ApiResponse> => {
    const res = await apiClient.put<ApiResponse>(`/owners/properties/${publicId}`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
    });
    return res.data;
  },

  deleteProperty: async (publicId: string): Promise<ApiResponse> => {
    const res = await apiClient.delete<ApiResponse>(`/owners/properties/${publicId}`);
    return res.data;
  }
};

// ==================== PROVINCES SERVICE ====================
export const provincesService = {
  getAll: async (): Promise<Province[]> => {
    const res = await apiClient.get<Province[]>('/provinces');
    return res.data || [];
  },

  getMunicipalities: async (provinceId: number): Promise<Municipality[]> => {
    const res = await apiClient.get<Municipality[]>(`/provinces/${provinceId}/municipalities`);
    return res.data || [];
  }
};

// ==================== CURRENCY SERVICE ====================
export const currencyService = {
  getRates: async (): Promise<CurrencyRatesResponse> => {
    const res = await apiClient.get<CurrencyRatesResponse>('/currency/rates');
    return res.data;
  }
};

// ==================== AGENTS SERVICE (public directory) ====================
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

// ==================== ADMIN SERVICE ====================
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
      headers: { 'Content-Type': 'application/json' }
    });
    return res.data;
  },

  reassignProperties: async (sourceAgentId: string, targetAgentId: string): Promise<ApiResponse> => {
    const res = await apiClient.post<ApiResponse>('/admin/agents/reassign-properties', null, {
      params: { sourceAgentId, targetAgentId }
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
      headers: { 'Content-Type': 'application/json' }
    });
    return res.data;
  },

  getDevelopers: async (): Promise<User[]> => {
    const res = await apiClient.get<User[]>('/admin/developers');
    return res.data || [];
  },

  toggleDeveloperStatus: async (userId: string, isActive: boolean): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/admin/developers/${userId}/toggle-status`, isActive, {
      headers: { 'Content-Type': 'application/json' }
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
  }
};

// ==================== CATALOGS SERVICE ====================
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
  }
};

// ==================== SIMULATOR SERVICE ====================
export const simulatorService = {
  calculate: async (params: { propertyPrice: number; downPayment: number; annualRate?: number; termInYears?: number }): Promise<MortgageSimulationResult> => {
    const res = await apiClient.post<MortgageSimulationResult>('/simulator/calculate', {
      propertyPrice: params.propertyPrice,
      downPayment: params.downPayment,
      annualRate: params.annualRate ?? 11.5,
      termInYears: params.termInYears ?? 20,
    });
    return res.data;
  }
};

// ==================== AVM SERVICE (Valuación Automatizada - F-01) ====================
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
  }
};

// ==================== LEAD PIPELINE SERVICE (Kanban - F-04) ====================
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
  }
};

// ==================== BUY ABILITY SERVICE (Capacidad de Compra - F-09) ====================
export const buyAbilityService = {
  evaluate: async (payload: BuyAbilityRequest): Promise<BuyAbilityResult> => {
    const res = await apiClient.post<BuyAbilityResult>('/buyability/evaluate', payload);
    return res.data;
  },
  getLast: async (): Promise<BuyAbilityResult | null> => {
    const res = await apiClient.get<BuyAbilityResult>('/buyability/last');
    return res.data || null;
  }
};

// ==================== REVIEWS SERVICE (Reseñas a Agentes - Ítem 2.9) ====================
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
  }
};

// ==================== COMMISSIONS SERVICE (Comisiones - Ítem 2.3) ====================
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
  }
};

// ==================== PROPERTY DOCUMENTS SERVICE (Documentos - Ítem 2.6) ====================
export const documentsService = {
  upload: async (propertyPublicId: string, documentType: string, file: File): Promise<ApiResponse> => {
    const formData = new FormData();
    formData.append('propertyPublicId', propertyPublicId);
    formData.append('documentType', documentType);
    formData.append('file', file);
    const res = await apiClient.post<ApiResponse>('/documents', formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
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
  }
};

// ==================== AI CONVERSATIONAL SEARCH SERVICE (F-17) ====================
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
  }
};
