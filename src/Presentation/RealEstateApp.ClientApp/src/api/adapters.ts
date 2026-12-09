import type {
  AgentVerification,
  Appointment,
  Commission,
  ComparableProperty,
  Favorite,
  Improvement,
  Lead,
  Offer,
  PagedResult,
  Property,
  PropertyDocument,
  PropertyImage,
  SubscriptionPlan,
  ValuationResult,
} from '../types';
import {
  type ApiRecord,
  asArray,
  asNumber,
  asOptionalNumber,
  asOptionalString,
  asRecord,
  asString,
  resolveOpaqueId,
} from './helpers';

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

export function adaptOffer(o: unknown): Offer {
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

export function adaptAppointment(a: unknown): Appointment {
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

export function adaptDocument(d: unknown): PropertyDocument {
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

export function adaptCommission(c: unknown): Commission {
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

export function adaptLead(l: unknown): Lead {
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

export function adaptSubscriptionPlan(p: unknown): SubscriptionPlan {
  const raw = asRecord(p);
  if (!raw) return p as SubscriptionPlan;
  const id = resolveOpaqueId(raw.publicId, raw.id);
  return {
    ...(raw as unknown as SubscriptionPlan),
    id,
    publicId: asOptionalString(raw.publicId) ?? (id || undefined),
  };
}

export function adaptFavorite(f: unknown): Favorite {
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

export function adaptValuation(v: unknown): ValuationResult {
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
    propertyPublicId: asOptionalString(raw.publicId) ?? (propertyId || undefined),
    comparables,
  };
}
