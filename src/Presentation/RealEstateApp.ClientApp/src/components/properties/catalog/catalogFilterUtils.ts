import type { FilterState, PropertyType, SaleType } from '../../../types';

export const CATALOG_PAGE_SIZE = 12;

export const FILTER_URL_KEYS: (keyof FilterState)[] = [
  'code', 'propertyTypeId', 'saleTypeId', 'minPrice', 'maxPrice',
  'minRooms', 'minBathrooms', 'minSizeInMeters', 'maxSizeInMeters',
  'provinceId', 'municipalityId', 'sector', 'agentId',
  'onlyFeatured', 'onlyVerifiedAgents', 'onlyFinanciable', 'onlyWithVirtualTour',
  'maxDistanceKm', 'improvementIds', 'page',
];

export const FILTER_LABELS: Record<string, string> = {
  code: 'Código',
  propertyTypeId: 'Tipo',
  saleTypeId: 'Modalidad',
  minPrice: 'Precio Mín',
  maxPrice: 'Precio Máx',
  minRooms: 'Habitaciones',
  minBathrooms: 'Baños',
  minSizeInMeters: 'Tamaño Mín',
  maxSizeInMeters: 'Tamaño Máx',
  provinceId: 'Provincia',
  municipalityId: 'Municipio',
  sector: 'Sector',
  agentId: 'Agente',
  onlyFeatured: 'Destacados',
  onlyVerifiedAgents: 'Verificados',
  onlyFinanciable: 'Financiable',
  onlyWithVirtualTour: 'Tour Virtual',
  maxDistanceKm: 'Distancia',
};

export function readFiltersFromURL(sp: URLSearchParams): FilterState {
  const f: FilterState = {};
  const num = (v: string | null) => (v ? Number(v) : undefined);
  const str = (v: string | null) => v || undefined;
  const bool = (v: string | null) => (v === 'true' ? true : undefined);

  f.code = str(sp.get('code'));
  f.propertyTypeId = num(sp.get('propertyTypeId'));
  f.saleTypeId = num(sp.get('saleTypeId'));
  f.minPrice = num(sp.get('minPrice'));
  f.maxPrice = num(sp.get('maxPrice'));
  f.minRooms = num(sp.get('minRooms'));
  f.minBathrooms = num(sp.get('minBathrooms'));
  f.minSizeInMeters = num(sp.get('minSizeInMeters'));
  f.maxSizeInMeters = num(sp.get('maxSizeInMeters'));
  f.provinceId = num(sp.get('provinceId'));
  f.municipalityId = num(sp.get('municipalityId'));
  f.sector = str(sp.get('sector'));
  f.agentId = str(sp.get('agentId'));
  f.onlyFeatured = bool(sp.get('onlyFeatured'));
  f.onlyVerifiedAgents = bool(sp.get('onlyVerifiedAgents'));
  f.onlyFinanciable = bool(sp.get('onlyFinanciable'));
  f.onlyWithVirtualTour = bool(sp.get('onlyWithVirtualTour'));
  f.maxDistanceKm = num(sp.get('maxDistanceKm'));
  f.userLat = num(sp.get('userLat'));
  f.userLng = num(sp.get('userLng'));
  const parsedPage = num(sp.get('page'));
  if (parsedPage && parsedPage >= 1) f.page = parsedPage;
  const imps = sp.getAll('improvementIds').map(Number).filter((n) => !Number.isNaN(n));
  if (imps.length > 0) f.improvementIds = imps;
  return f;
}

export function writeFiltersToURL(filters: FilterState): URLSearchParams {
  const params = new URLSearchParams();
  FILTER_URL_KEYS.forEach((k) => {
    const v = filters[k];
    if (v === undefined || v === '' || v === null || v === false) return;
    if (Array.isArray(v)) {
      v.forEach((item) => params.append('improvementIds', String(item)));
      return;
    }
    params.set(k, String(v));
  });
  if (filters.userLat) params.set('userLat', String(filters.userLat));
  if (filters.userLng) params.set('userLng', String(filters.userLng));
  return params;
}

export function getFilterDisplayValue(
  key: string,
  value: unknown,
  propertyTypes: PropertyType[],
  saleTypes: SaleType[],
): string {
  if (typeof value === 'boolean') return '';
  if (key === 'propertyTypeId') {
    return propertyTypes.find((pt) => pt.id === Number(value))?.name ?? String(value);
  }
  if (key === 'saleTypeId') {
    return saleTypes.find((st) => st.id === Number(value))?.name ?? String(value);
  }
  if (key === 'minPrice') return `>= RD$ ${Number(value).toLocaleString()}`;
  if (key === 'maxPrice') return `<= RD$ ${Number(value).toLocaleString()}`;
  if (key === 'minRooms') return `${value}+ habs`;
  if (key === 'minBathrooms') return `${value}+ baños`;
  if (key === 'minSizeInMeters') return `>= ${value} m²`;
  if (key === 'maxSizeInMeters') return `<= ${value} m²`;
  if (Array.isArray(value)) return `${value.length} seleccionadas`;
  return String(value);
}
