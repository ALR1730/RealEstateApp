import { apiClient } from './axiosClient';
import { 
  AuthResponse,
  PagedResult,
  Property, 
  Offer, 
  Appointment, 
  ChatMessage, 
  SavedSearch, 
  PropertyType, 
  SaleType, 
  Improvement, 
  DashboardKPIs,
  MortgageSimulationResult,
  User,
  PriceHistory,
  ValuationResult,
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
  SubscriptionPlan,
  SubscriptionPlanInput,
  AiSearchInterpretation,
  AiSearchSuggestions
} from '../types';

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

  registerClient: async (data: any): Promise<any> => {
    const res = await apiClient.post('/account/register-client', data);
    return res.data;
  },

  registerAgent: async (data: any): Promise<any> => {
    const res = await apiClient.post('/account/register-agent', data);
    return res.data;
  },

  confirmEmail: async (userId: string, token: string): Promise<any> => {
    const res = await apiClient.get('/account/confirm-email', {
      params: { userId, token },
    });
    return res.data;
  },

  getProfile: async (): Promise<any> => {
    const res = await apiClient.get('/account/profile');
    return res.data;
  },

  updateProfile: async (formData: FormData): Promise<any> => {
    const res = await apiClient.put('/account/profile', formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
    });
    return res.data;
  },

  changePassword: async (data: any): Promise<any> => {
    const res = await apiClient.post('/account/change-password', data);
    return res.data;
  },

  forgotPassword: async (email: string): Promise<any> => {
    const res = await apiClient.post('/account/forgot-password', { email });
    return res.data;
  },

  resetPassword: async (data: any): Promise<any> => {
    const res = await apiClient.post('/account/reset-password', data);
    return res.data;
  },

  getActivity: async (): Promise<any[]> => {
    const res = await apiClient.get<any[]>('/account/activity');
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
export function adaptProperty(p: any): Property {
  if (!p) return p;

  const resolvedId = resolveOpaqueId(p.publicId, p.id);

  let normalizedStatus = p.status || 'Available';
  if (normalizedStatus === 'Disponible' || normalizedStatus === 'Available') {
    normalizedStatus = 'Available';
  } else if (normalizedStatus === 'Reservada' || normalizedStatus === 'Reserved') {
    normalizedStatus = 'Reserved';
  } else if (normalizedStatus === 'Vendida' || normalizedStatus === 'Sold') {
    normalizedStatus = 'Sold';
  }

  const images = Array.isArray(p.images)
    ? p.images.map((img: any, index: number) => {
        if (typeof img === 'string') {
          return { id: index + 1, propertyId: resolvedId, imageUrl: img, isMain: index === 0 };
        }
        if (img && typeof img === 'object') {
          return {
            id: img.id ?? index + 1,
            propertyId: resolveOpaqueId(img.propertyPublicId, img.propertyId ?? resolvedId),
            imageUrl: img.imageUrl || img.url || '',
            isMain: img.isMain ?? index === 0,
          };
        }
        return img;
      })
    : [];

  const improvements = Array.isArray(p.improvements)
    ? p.improvements.map((imp: any, index: number) => {
        if (typeof imp === 'string') {
          return { id: index + 1, name: imp };
        }
        return imp;
      })
    : [];

  return {
    ...p,
    id: resolvedId,
    publicId: p.publicId ?? (resolvedId || undefined),
    status: normalizedStatus,
    bedrooms: p.bedrooms ?? p.rooms ?? 0,
    rooms: p.rooms ?? p.bedrooms ?? 0,
    landSizeMeters: p.landSizeMeters ?? p.sizeInMeters ?? 0,
    sizeInMeters: p.sizeInMeters ?? p.landSizeMeters ?? 0,
    videoTourUrl: p.videoTourUrl ?? p.videoUrl ?? '',
    videoUrl: p.videoUrl ?? p.videoTourUrl ?? '',
    virtualTour360Url: p.virtualTour360Url ?? p.tour360Url ?? '',
    tour360Url: p.tour360Url ?? p.virtualTour360Url ?? '',
    images,
    improvements,
  };
}

export function adaptProperties(props: any[]): Property[] {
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

  if (payload && typeof payload === 'object') {
    const raw = payload as Partial<PagedResult<any>>;
    const items = adaptProperties(Array.isArray(raw.items) ? raw.items : []);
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
      hasPreviousPage: raw.hasPreviousPage ?? page > 1,
      hasNextPage: raw.hasNextPage ?? page < totalPages,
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

export function adaptVerification(v: any): any {
  if (!v) return v;
  const resolvedId = resolveOpaqueId(v.publicId, v.id);
  let status = v.status;
  if (status === 'Pendiente' || status === 'Pending') status = 'Pending';
  else if (status === 'Aprobado' || status === 'Approved') status = 'Approved';
  else if (status === 'Rechazado' || status === 'Rejected') status = 'Rejected';
  return { ...v, id: resolvedId, publicId: v.publicId ?? (resolvedId || undefined), status };
}

function adaptOffer(o: any): Offer {
  if (!o) return o;
  const id = resolveOpaqueId(o.publicId, o.id);
  const propertyId = resolveOpaqueId(o.propertyPublicId, o.propertyId);
  return {
    ...o,
    id,
    publicId: o.publicId ?? (id || undefined),
    propertyId,
    propertyPublicId: o.propertyPublicId ?? (propertyId || undefined),
    clientId: o.clientId ?? o.clienteId ?? '',
    clientName: o.clientName ?? o.clienteName,
    amount: o.amount ?? o.montoOfertado ?? 0,
    created: o.created ?? o.fechaOferta,
  };
}

function adaptAppointment(a: any): Appointment {
  if (!a) return a;
  const id = resolveOpaqueId(a.publicId, a.id);
  const propertyId = resolveOpaqueId(a.propertyPublicId, a.propertyId);
  return {
    ...a,
    id,
    publicId: a.publicId ?? (id || undefined),
    propertyId,
    propertyPublicId: a.propertyPublicId ?? (propertyId || undefined),
    clientId: a.clientId ?? a.clienteId ?? '',
    clientName: a.clientName ?? a.clienteName,
    date: a.date ?? a.appointmentDate ?? '',
    clientNotes: a.clientNotes ?? a.notes,
  };
}

function adaptDocument(d: any): PropertyDocument {
  if (!d) return d;
  const id = resolveOpaqueId(d.publicId, d.id);
  const propertyId = resolveOpaqueId(d.propertyPublicId, d.propertyId);
  return {
    ...d,
    id,
    publicId: d.publicId ?? (id || undefined),
    propertyId,
    propertyPublicId: d.propertyPublicId ?? (propertyId || undefined),
  };
}

function adaptCommission(c: any): Commission {
  if (!c) return c;
  const id = resolveOpaqueId(c.publicId, c.id);
  const propertyId = resolveOpaqueId(c.propertyPublicId, c.propertyId);
  const offerId = resolveOpaqueId(c.offerPublicId, c.offerId);
  return {
    ...c,
    id,
    publicId: c.publicId ?? (id || undefined),
    propertyId,
    propertyPublicId: c.propertyPublicId ?? (propertyId || undefined),
    offerId,
    offerPublicId: c.offerPublicId ?? (offerId || undefined),
  };
}

function adaptLead(l: any): Lead {
  if (!l) return l;
  const id = resolveOpaqueId(l.publicId, l.id);
  const propertyId = resolveOpaqueId(l.propertyPublicId, l.propertyId) || undefined;
  return {
    ...l,
    id,
    publicId: l.publicId ?? (id || undefined),
    propertyId,
    propertyPublicId: l.propertyPublicId ?? propertyId,
  };
}

function adaptSubscriptionPlan(p: any): SubscriptionPlan {
  if (!p) return p;
  const id = resolveOpaqueId(p.publicId, p.id);
  return {
    ...p,
    id,
    publicId: p.publicId ?? (id || undefined),
  };
}

function adaptFavorite(f: any): any {
  if (!f) return f;
  const id = resolveOpaqueId(f.publicId, f.id);
  const propertyId = resolveOpaqueId(f.propertyPublicId, f.propertyId);
  return {
    ...f,
    id: id || undefined,
    publicId: f.publicId ?? (id || undefined),
    propertyId,
    propertyPublicId: f.propertyPublicId ?? (propertyId || undefined),
  };
}

function adaptValuation(v: any): ValuationResult {
  if (!v) return v;
  const propertyId = resolveOpaqueId(v.propertyPublicId, v.propertyId);
  return {
    ...v,
    propertyId,
    propertyPublicId: v.propertyPublicId ?? (propertyId || undefined),
    comparables: Array.isArray(v.comparables)
      ? v.comparables.map((c: any) => {
          const comparableId = resolveOpaqueId(c.propertyPublicId, c.propertyId);
          return {
            ...c,
            propertyId: comparableId,
            propertyPublicId: c.propertyPublicId ?? (comparableId || undefined),
          };
        })
      : [],
  };
}

// ==================== PROPERTIES SERVICE ====================
export const propertiesService = {
  getPaged: async (params?: Record<string, unknown>): Promise<PagedResult<Property>> => {
    const res = await apiClient.get<PagedResult<any> | any[]>('/properties', { params });
    return adaptPagedProperties(res.data);
  },

  getAll: async (params?: Record<string, unknown>): Promise<Property[]> => {
    const paged = await propertiesService.getPaged(params);
    return paged.items;
  },

  getById: async (publicId: string): Promise<Property> => {
    const res = await apiClient.get<any>(`/properties/${publicId}`);
    return adaptProperty(res.data);
  },

  getByCode: async (code: string): Promise<Property> => {
    const res = await apiClient.get<any>(`/properties/code/${code}`);
    return adaptProperty(res.data);
  },

  getMyProperties: async (): Promise<Property[]> => {
    const res = await apiClient.get<any[]>('/properties/my-properties');
    return adaptProperties(res.data || []);
  },

  create: async (formData: FormData): Promise<any> => {
    const res = await apiClient.post('/properties', formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
    });
    return res.data;
  },

  update: async (publicId: string, formData: FormData): Promise<any> => {
    const res = await apiClient.put(`/properties/${publicId}`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
    });
    return res.data;
  },

  delete: async (publicId: string): Promise<any> => {
    const res = await apiClient.delete(`/properties/${publicId}`);
    return res.data;
  },

  toggleFeatured: async (publicId: string, durationDays: number = 30): Promise<any> => {
    const res = await apiClient.post(`/properties/${publicId}/toggle-featured?durationDays=${durationDays}`);
    return res.data;
  },

  reassign: async (publicId: string, newAgentId: string): Promise<any> => {
    const res = await apiClient.post(`/properties/${publicId}/reassign`, { newAgentId });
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
    const res = await apiClient.get<any[]>('/offers/my-offers');
    return (res.data || []).map(adaptOffer);
  },

  getReceivedOffers: async (): Promise<Offer[]> => {
    const res = await apiClient.get<any[]>('/offers/received');
    return (res.data || []).map(adaptOffer);
  },

  makeOffer: async (data: { propertyId: string; amount: number; notes?: string }): Promise<any> => {
    const res = await apiClient.post('/offers', {
      propertyPublicId: data.propertyId,
      montoOfertado: data.amount,
      notes: data.notes,
    });
    return res.data;
  },

  acceptOffer: async (offerPublicId: string): Promise<any> => {
    const res = await apiClient.post(`/offers/${offerPublicId}/accept`);
    return res.data;
  },

  rejectOffer: async (offerPublicId: string): Promise<any> => {
    const res = await apiClient.post(`/offers/${offerPublicId}/reject`);
    return res.data;
  },

  counterOffer: async (offerPublicId: string, data: { amount: number; message?: string }): Promise<any> => {
    const res = await apiClient.post(`/offers/${offerPublicId}/counter-offer`, {
      counterAmount: data.amount,
      counterMessage: data.message,
    });
    return res.data;
  },

  acceptCounterOffer: async (offerPublicId: string): Promise<any> => {
    const res = await apiClient.post(`/offers/${offerPublicId}/accept-counter`);
    return res.data;
  },

  rejectCounterOffer: async (offerPublicId: string): Promise<any> => {
    const res = await apiClient.post(`/offers/${offerPublicId}/reject-counter`);
    return res.data;
  }
};

// ==================== APPOINTMENTS SERVICE ====================
export const appointmentsService = {
  getMyAppointments: async (): Promise<Appointment[]> => {
    const res = await apiClient.get<any[]>('/appointments/my-appointments');
    return (res.data || []).map(adaptAppointment);
  },

  requestAppointment: async (data: { propertyId: string; date: string; timeSlot: string; clientNotes?: string }): Promise<any> => {
    const appointmentDate = combineDateAndTime(data.date, data.timeSlot);
    const res = await apiClient.post('/appointments', {
      propertyPublicId: data.propertyId,
      appointmentDate,
      comments: data.clientNotes ?? '',
    });
    return adaptAppointment(res.data);
  },

  confirmAppointment: async (publicId: string, notes?: string): Promise<any> => {
    const res = await apiClient.patch(`/appointments/${publicId}/confirm`, notes || null, {
      headers: { 'Content-Type': 'application/json' }
    });
    return res.data;
  },

  cancelAppointment: async (publicId: string, reason?: string): Promise<any> => {
    const res = await apiClient.patch(`/appointments/${publicId}/cancel`, reason || null, {
      headers: { 'Content-Type': 'application/json' }
    });
    return res.data;
  },

  completeAppointment: async (publicId: string, notes?: string): Promise<any> => {
    const res = await apiClient.patch(`/appointments/${publicId}/complete`, notes || null, {
      headers: { 'Content-Type': 'application/json' }
    });
    return res.data;
  }
};

// ==================== FAVORITES SERVICE ====================
export const favoritesService = {
  getAll: async (): Promise<any[]> => {
    const res = await apiClient.get<any[]>('/favorites');
    return (res.data || []).map(adaptFavorite);
  },

  checkIsFavorite: async (propertyPublicId: string): Promise<boolean> => {
    const res = await apiClient.get<boolean>(`/favorites/check/${propertyPublicId}`);
    return res.data;
  },

  add: async (propertyPublicId: string): Promise<any> => {
    const res = await apiClient.post(`/favorites/${propertyPublicId}`);
    return res.data;
  },

  remove: async (propertyPublicId: string): Promise<any> => {
    const res = await apiClient.delete(`/favorites/${propertyPublicId}`);
    return res.data;
  }
};

// ==================== SAVED SEARCHES SERVICE ====================
export const savedSearchesService = {
  getAll: async (): Promise<SavedSearch[]> => {
    const res = await apiClient.get<SavedSearch[]>('/savedsearches');
    return res.data || [];
  },

  save: async (data: any): Promise<any> => {
    const res = await apiClient.post('/savedsearches', data);
    return res.data;
  },

  toggleAlerts: async (id: number): Promise<any> => {
    const res = await apiClient.patch(`/savedsearches/${id}/toggle-alerts`);
    return res.data;
  },

  delete: async (id: number): Promise<any> => {
    const res = await apiClient.delete(`/savedsearches/${id}`);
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

  sendMessage: async (data: { propertyId?: number | string; recipientId: string; messageContent: string }): Promise<any> => {
    const payload = isGuidString(data.propertyId)
      ? { propertyPublicId: data.propertyId, recipientId: data.recipientId, messageContent: data.messageContent }
      : data;
    const res = await apiClient.post('/chats/send', payload);
    return res.data;
  }
};

// ==================== VERIFICATIONS (KYC) SERVICE ====================
export const verificationsService = {
  getAll: async (): Promise<any[]> => {
    const res = await apiClient.get<any[]>('/verifications');
    return (res.data || []).map(adaptVerification);
  },

  getMyStatus: async (): Promise<any> => {
    const res = await apiClient.get<any>('/verifications/my-status');
    return adaptVerification(res.data);
  },

  submit: async (formData: FormData): Promise<any> => {
    const res = await apiClient.post('/verifications/submit', formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
    });
    return res.data;
  },

  approve: async (publicId: string): Promise<any> => {
    const res = await apiClient.post(`/verifications/${publicId}/approve`);
    return res.data;
  },

  reject: async (publicId: string, reason: string): Promise<any> => {
    const res = await apiClient.post(`/verifications/${publicId}/reject`, { reason });
    return res.data;
  }
};

// ==================== SUBSCRIPTIONS SERVICE ====================
export const subscriptionsService = {
  getPlans: async (): Promise<SubscriptionPlan[]> => {
    const res = await apiClient.get<any[]>('/subscriptions/plans');
    return (res.data || []).map(adaptSubscriptionPlan);
  },

  getMySubscription: async (): Promise<any> => {
    const res = await apiClient.get<any>('/subscriptions/my-subscription');
    const sub = res.data;
    if (!sub) return sub;
    const resolvedPlanId = resolveOpaqueId(sub.planPublicId, sub.subscriptionPlanId);
    return {
      ...sub,
      subscriptionPlanId: resolvedPlanId || sub.subscriptionPlanId,
      planPublicId: sub.planPublicId ?? (isGuidString(resolvedPlanId) ? resolvedPlanId : undefined),
    };
  },

  upgrade: async (planPublicId: string, paymentMethodId?: string, idempotencyKey?: string): Promise<any> => {
    const key =
      idempotencyKey ||
      (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function'
        ? crypto.randomUUID()
        : `sub-${Date.now()}-${Math.random().toString(36).slice(2, 10)}`);
    const res = await apiClient.post(
      '/subscriptions/upgrade',
      { planPublicId, paymentMethodId },
      { headers: { 'Idempotency-Key': key } }
    );
    return res.data;
  },

  updatePlanCommission: async (planPublicId: string, percentage: number): Promise<any> => {
    const res = await apiClient.patch(`/subscriptions/plans/${planPublicId}/commission`, { percentage });
    return res.data;
  },

  // ==================== Administración de planes (CRUD) ====================
  getAdminPlans: async (): Promise<SubscriptionPlan[]> => {
    const res = await apiClient.get<any[]>('/subscriptions/admin/plans');
    return (res.data || []).map(adaptSubscriptionPlan);
  },

  getAdminPlan: async (planPublicId: string): Promise<SubscriptionPlan> => {
    const res = await apiClient.get<any>(`/subscriptions/admin/plans/${planPublicId}`);
    return adaptSubscriptionPlan(res.data);
  },

  createPlan: async (model: SubscriptionPlanInput): Promise<any> => {
    const res = await apiClient.post('/subscriptions/admin/plans', model);
    return res.data;
  },

  updatePlan: async (planPublicId: string, model: SubscriptionPlanInput): Promise<any> => {
    const res = await apiClient.put(`/subscriptions/admin/plans/${planPublicId}`, model);
    return res.data;
  },

  setPlanActive: async (planPublicId: string, isActive: boolean): Promise<any> => {
    const res = await apiClient.patch(`/subscriptions/admin/plans/${planPublicId}/active`, { isActive });
    return res.data;
  },

  deletePlan: async (planPublicId: string): Promise<any> => {
    const res = await apiClient.delete(`/subscriptions/admin/plans/${planPublicId}`);
    return res.data;
  }
};

// ==================== OWNERS SERVICE ====================
export const ownersService = {
  getMyProperties: async (): Promise<any> => {
    const res = await apiClient.get('/owners/my-properties');
    if (res.data && Array.isArray(res.data.properties)) {
      return {
        ...res.data,
        properties: adaptProperties(res.data.properties),
      };
    }
    return res.data;
  },

  createProperty: async (formData: FormData): Promise<any> => {
    const res = await apiClient.post('/owners/properties', formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
    });
    return res.data;
  },

  getProperty: async (publicId: string): Promise<any> => {
    const res = await apiClient.get(`/owners/properties/${publicId}`);
    return adaptProperty(res.data);
  },

  updateProperty: async (publicId: string, formData: FormData): Promise<any> => {
    const res = await apiClient.put(`/owners/properties/${publicId}`, formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
    });
    return res.data;
  },

  deleteProperty: async (publicId: string): Promise<any> => {
    const res = await apiClient.delete(`/owners/properties/${publicId}`);
    return res.data;
  }
};

// ==================== PROVINCES SERVICE ====================
export const provincesService = {
  getAll: async (): Promise<any[]> => {
    const res = await apiClient.get<any[]>('/provinces');
    return res.data || [];
  },

  getMunicipalities: async (provinceId: number): Promise<any[]> => {
    const res = await apiClient.get<any[]>(`/provinces/${provinceId}/municipalities`);
    return res.data || [];
  }
};

// ==================== CURRENCY SERVICE ====================
export const currencyService = {
  getRates: async (): Promise<any> => {
    const res = await apiClient.get('/currency/rates');
    return res.data;
  }
};

// ==================== AGENTS SERVICE (public directory) ====================
export const agentsService = {
  getPublicAgents: async (): Promise<any[]> => {
    const res = await apiClient.get<any[]>('/agents');
    return res.data || [];
  },

  getPublicAgentById: async (id: string): Promise<any> => {
    const res = await apiClient.get<any>(`/agents/${id}`);
    return res.data;
  },
};

// ==================== ADMIN SERVICE ====================
export const adminService = {
  getDashboardKPIs: async (): Promise<DashboardKPIs> => {
    const res = await apiClient.get<DashboardKPIs>('/admin/dashboard-kpis');
    return res.data;
  },

  getAgents: async (): Promise<any[]> => {
    const res = await apiClient.get<any[]>('/admin/agents');
    return res.data || [];
  },

  toggleAgentStatus: async (agentId: string, isActive: boolean): Promise<any> => {
    const res = await apiClient.patch(`/admin/agents/${agentId}/toggle-status`, isActive, {
      headers: { 'Content-Type': 'application/json' }
    });
    return res.data;
  },

  reassignProperties: async (sourceAgentId: string, targetAgentId: string): Promise<any> => {
    const res = await apiClient.post('/admin/agents/reassign-properties', null, {
      params: { sourceAgentId, targetAgentId }
    });
    return res.data;
  },

  deleteAgent: async (agentId: string): Promise<any> => {
    const res = await apiClient.delete(`/admin/agents/${agentId}`);
    return res.data;
  },

  getAdmins: async (): Promise<any[]> => {
    const res = await apiClient.get<any[]>('/admin/admins');
    return res.data || [];
  },

  toggleAdminStatus: async (userId: string, isActive: boolean): Promise<any> => {
    const res = await apiClient.patch(`/admin/admins/${userId}/toggle-status`, isActive, {
      headers: { 'Content-Type': 'application/json' }
    });
    return res.data;
  },

  getDevelopers: async (): Promise<any[]> => {
    const res = await apiClient.get<any[]>('/admin/developers');
    return res.data || [];
  },

  toggleDeveloperStatus: async (userId: string, isActive: boolean): Promise<any> => {
    const res = await apiClient.patch(`/admin/developers/${userId}/toggle-status`, isActive, {
      headers: { 'Content-Type': 'application/json' }
    });
    return res.data;
  },

  createDeveloper: async (data: any): Promise<any> => {
    const res = await apiClient.post('/admin/developers', data);
    return res.data;
  },

  updateDeveloper: async (userId: string, data: any): Promise<any> => {
    const res = await apiClient.put(`/admin/developers/${userId}`, data);
    return res.data;
  },

  createAdmin: async (data: any): Promise<any> => {
    const res = await apiClient.post('/admin/admins', data);
    return res.data;
  }
};

// ==================== CATALOGS SERVICE ====================
export const catalogsService = {
  getPropertyTypes: async (): Promise<PropertyType[]> => {
    const res = await apiClient.get<PropertyType[]>('/propertytypes');
    return res.data || [];
  },

  createPropertyType: async (data: { name: string; description: string }): Promise<any> => {
    const res = await apiClient.post('/propertytypes', data);
    return res.data;
  },

  updatePropertyType: async (id: number, data: { name: string; description: string }): Promise<any> => {
    const res = await apiClient.put(`/propertytypes/${id}`, data);
    return res.data;
  },

  deletePropertyType: async (id: number): Promise<any> => {
    const res = await apiClient.delete(`/propertytypes/${id}`);
    return res.data;
  },

  getSaleTypes: async (): Promise<SaleType[]> => {
    const res = await apiClient.get<SaleType[]>('/saletypes');
    return res.data || [];
  },

  createSaleType: async (data: { name: string; description: string }): Promise<any> => {
    const res = await apiClient.post('/saletypes', data);
    return res.data;
  },

  updateSaleType: async (id: number, data: { name: string; description: string }): Promise<any> => {
    const res = await apiClient.put(`/saletypes/${id}`, data);
    return res.data;
  },

  deleteSaleType: async (id: number): Promise<any> => {
    const res = await apiClient.delete(`/saletypes/${id}`);
    return res.data;
  },

  getImprovements: async (): Promise<Improvement[]> => {
    const res = await apiClient.get<Improvement[]>('/improvements');
    return res.data || [];
  },

  createImprovement: async (data: { name: string; description: string }): Promise<any> => {
    const res = await apiClient.post('/improvements', data);
    return res.data;
  },

  updateImprovement: async (id: number, data: { name: string; description: string }): Promise<any> => {
    const res = await apiClient.put(`/improvements/${id}`, data);
    return res.data;
  },

  deleteImprovement: async (id: number): Promise<any> => {
    const res = await apiClient.delete(`/improvements/${id}`);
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
    const res = await apiClient.get<any>(`/valuation/properties/${propertyPublicId}/valuation`, {
      params: { searchRadiusKm: searchRadiusKm ?? 5 },
    });
    return adaptValuation(res.data);
  },
  getLast: async (propertyPublicId: string): Promise<ValuationResult | null> => {
    const res = await apiClient.get<any>(`/valuation/properties/${propertyPublicId}/valuation/last`);
    return res.data ? adaptValuation(res.data) : null;
  }
};

// ==================== LEAD PIPELINE SERVICE (Kanban - F-04) ====================
export const leadPipelineService = {
  getAll: async (): Promise<Lead[]> => {
    const res = await apiClient.get<any[]>('/leads');
    return (res.data || []).map(adaptLead);
  },
  getByStage: async (stage: string): Promise<Lead[]> => {
    const res = await apiClient.get<any[]>(`/leads/stage/${encodeURIComponent(stage)}`);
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
    const res = await apiClient.get<any>(`/leads/${publicId}`);
    return adaptLead(res.data);
  },
  create: async (payload: CreateLeadPayload): Promise<Lead> => {
    const body = {
      ...payload,
      propertyPublicId: payload.propertyPublicId ?? (isGuidString(payload.propertyId) ? payload.propertyId : undefined),
    };
    const res = await apiClient.post<any>('/leads', body);
    return adaptLead(res.data);
  },
  update: async (publicId: string, payload: UpdateLeadPayload): Promise<Lead> => {
    const body = {
      ...payload,
      propertyPublicId: payload.propertyPublicId ?? (isGuidString(payload.propertyId) ? payload.propertyId : undefined),
    };
    const res = await apiClient.put<any>(`/leads/${publicId}`, body);
    return adaptLead(res.data);
  },
  moveToStage: async (publicId: string, stage: string): Promise<Lead> => {
    const res = await apiClient.patch<any>(`/leads/${publicId}/stage`, { stage });
    return adaptLead(res.data);
  },
  updateSortOrder: async (publicId: string, sortOrder: number): Promise<Lead> => {
    const res = await apiClient.patch<any>(`/leads/${publicId}/sort-order`, { sortOrder });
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

  create: async (data: { agentId: string; propertyId: string; rating: number; comment?: string }): Promise<any> => {
    const payload = isGuidString(data.propertyId)
      ? { agentId: data.agentId, propertyPublicId: data.propertyId, rating: data.rating, comment: data.comment }
      : data;
    const res = await apiClient.post('/reviews', payload);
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
    const res = await apiClient.get<any[]>('/commissions/my-commissions');
    return (res.data || []).map(adaptCommission);
  },

  getMySummary: async (): Promise<CommissionSummary> => {
    const res = await apiClient.get<CommissionSummary>('/commissions/my-commissions/summary');
    return res.data;
  },

  getAll: async (): Promise<Commission[]> => {
    const res = await apiClient.get<any[]>('/commissions');
    return (res.data || []).map(adaptCommission);
  },

  markAsPaid: async (commissionPublicId: string): Promise<any> => {
    const res = await apiClient.patch(`/commissions/${commissionPublicId}/pay`);
    return res.data;
  }
};

// ==================== PROPERTY DOCUMENTS SERVICE (Documentos - Ítem 2.6) ====================
export const documentsService = {
  upload: async (propertyPublicId: string, documentType: string, file: File): Promise<any> => {
    const formData = new FormData();
    formData.append('propertyPublicId', propertyPublicId);
    formData.append('documentType', documentType);
    formData.append('file', file);
    const res = await apiClient.post('/documents', formData, {
      headers: { 'Content-Type': 'multipart/form-data' }
    });
    return res.data;
  },

  getByProperty: async (propertyPublicId: string): Promise<PropertyDocument[]> => {
    const res = await apiClient.get<any[]>(`/documents/property/${propertyPublicId}`);
    return (res.data || []).map(adaptDocument);
  },

  getAll: async (): Promise<PropertyDocument[]> => {
    const res = await apiClient.get<any[]>('/documents');
    return (res.data || []).map(adaptDocument);
  },

  getDownloadUrl: async (documentPublicId: string): Promise<string> => {
    const res = await apiClient.get<{ url: string }>(`/documents/${documentPublicId}/download-url`);
    return res.data.url;
  },

  remove: async (documentPublicId: string): Promise<any> => {
    const res = await apiClient.delete(`/documents/${documentPublicId}`);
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

