export type ApiRecord = Record<string, unknown>;

export interface ApiResponse {
  hasError?: boolean;
  error?: string;
  message?: string;
  success?: boolean;
  [key: string]: unknown;
}

export const GUID_REGEX = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export function asRecord(value: unknown): ApiRecord | null {
  return value !== null && typeof value === 'object' && !Array.isArray(value)
    ? (value as ApiRecord)
    : null;
}

export function asArray(value: unknown): unknown[] {
  return Array.isArray(value) ? value : [];
}

export function asString(value: unknown, fallback = ''): string {
  return typeof value === 'string' ? value : fallback;
}

export function asOptionalString(value: unknown): string | undefined {
  return typeof value === 'string' ? value : undefined;
}

export function asNumber(value: unknown, fallback = 0): number {
  return typeof value === 'number' && !Number.isNaN(value) ? value : fallback;
}

export function asOptionalNumber(value: unknown): number | undefined {
  return typeof value === 'number' && !Number.isNaN(value) ? value : undefined;
}

export function asBoolean(value: unknown, fallback = false): boolean {
  return typeof value === 'boolean' ? value : fallback;
}

export function resolveOpaqueId(primary?: unknown, fallback?: unknown): string {
  if (typeof primary === 'string' && primary.trim().length > 0) return primary.trim();
  if (typeof fallback === 'string' && fallback.trim().length > 0) return fallback.trim();
  if (typeof fallback === 'number' && !Number.isNaN(fallback)) return String(fallback);
  return '';
}

export function isGuidString(value: unknown): value is string {
  return typeof value === 'string' && GUID_REGEX.test(value.trim());
}

export function combineDateAndTime(date: string, timeSlot: string): string {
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
