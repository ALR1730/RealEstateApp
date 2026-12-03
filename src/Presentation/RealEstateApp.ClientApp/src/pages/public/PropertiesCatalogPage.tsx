import React, { useState, useEffect, useRef } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Property, PropertyType, SaleType, FilterState, AiSearchInterpretation } from '../../types';
import { propertiesService, catalogsService, favoritesService, savedSearchesService } from '../../api/services';
import { PropertyCard } from '../../components/properties/PropertyCard';
import { PropertyFilter } from '../../components/properties/PropertyFilter';
import { AiSearchBar } from '../../components/properties/AiSearchBar';
import { Loader } from '../../components/common/Loader';
import { useAuth } from '../../context/AuthContext';
import { useLanguage } from '../../context/LanguageContext';
import { LayoutGrid, List, SlidersHorizontal, ArrowUpDown, BookmarkPlus, X } from 'lucide-react';

const FILTER_URL_KEYS: (keyof FilterState)[] = [
  'code', 'propertyTypeId', 'saleTypeId', 'minPrice', 'maxPrice',
  'minRooms', 'minBathrooms', 'minSizeInMeters', 'maxSizeInMeters',
  'provinceId', 'municipalityId', 'sector', 'agentId',
  'onlyFeatured', 'onlyVerifiedAgents', 'onlyFinanciable', 'onlyWithVirtualTour',
  'maxDistanceKm', 'improvementIds', 'page',
];

const CATALOG_PAGE_SIZE = 12;

const FILTER_LABELS: Record<string, string> = {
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

function readFiltersFromURL(sp: URLSearchParams): FilterState {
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

function writeFiltersToURL(filters: FilterState): URLSearchParams {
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

export const PropertiesCatalogPage: React.FC = () => {
  const [searchParams, setSearchParams] = useSearchParams();
  const { isAuthenticated, isClient } = useAuth();
  const { t } = useLanguage();
  const [properties, setProperties] = useState<Property[]>([]);
  const [totalCount, setTotalCount] = useState<number>(0);
  const [totalPages, setTotalPages] = useState<number>(0);
  const [propertyTypes, setPropertyTypes] = useState<PropertyType[]>([]);
  const [saleTypes, setSaleTypes] = useState<SaleType[]>([]);
  const [favoriteIds, setFavoriteIds] = useState<Set<string>>(new Set());
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [sortBy, setSortBy] = useState<string>('featured');
  const [viewMode, setViewMode] = useState<'grid' | 'list'>('grid');
  const [showSaveModal, setShowSaveModal] = useState(false);
  const [saveName, setSaveName] = useState('');
  const [saveAlerts, setSaveAlerts] = useState(false);

  const [filters, setFilters] = useState<FilterState>(() => readFiltersFromURL(searchParams));
  const lastAppliedUrl = useRef(searchParams.toString());

  useEffect(() => {
    const url = searchParams.toString();
    if (url === lastAppliedUrl.current) return;
    lastAppliedUrl.current = url;
    setFilters(readFiltersFromURL(searchParams));
  }, [searchParams]);

  useEffect(() => {
    let isMounted = true;
    const fetchCatalogData = async () => {
      try {
        setIsLoading(true);
        const cleanParams: Record<string, string | number | boolean | string[]> = {
          page: filters.page && filters.page >= 1 ? filters.page : 1,
          pageSize: CATALOG_PAGE_SIZE,
        };
        Object.entries(filters).forEach(([k, v]) => {
          if (k === 'page' || k === 'pageSize') return;
          if (v === undefined || v === '' || v === null || v === false) return;
          if (Array.isArray(v)) {
            cleanParams.ImprovementIds = v.map(String);
            return;
          }
          cleanParams[k] = v;
        });
        const [pagedProps, types, sales] = await Promise.all([
          propertiesService.getPaged(cleanParams),
          catalogsService.getPropertyTypes(),
          catalogsService.getSaleTypes(),
        ]);

        if (!isMounted) return;
        setProperties(pagedProps.items);
        setTotalCount(pagedProps.totalCount);
        setTotalPages(pagedProps.totalPages);
        setPropertyTypes(types);
        setSaleTypes(sales);

        if (isAuthenticated && isClient) {
          try {
            const favs = await favoritesService.getAll();
            if (isMounted) {
              setFavoriteIds(new Set(favs.map((f) => f.propertyId)));
            }
          } catch {
            // ignore
          }
        }
      } catch (err) {
        console.error("Error loading catalog:", err);
      } finally {
        if (isMounted) {
          setIsLoading(false);
        }
      }
    };

    fetchCatalogData();
    return () => {
      isMounted = false;
    };
  }, [filters, isAuthenticated, isClient]);

  const applyFiltersAndUrl = (nextFilters: FilterState) => {
    const nextParams = writeFiltersToURL(nextFilters);
    lastAppliedUrl.current = nextParams.toString();
    setFilters(nextFilters);
    setSearchParams(nextParams);
  };

  const handleFilterChange = (newFilters: FilterState) => {
    applyFiltersAndUrl({ ...newFilters, page: 1 });
  };

  const handlePageChange = (nextPage: number) => {
    const safeTotalPages = totalPages > 0 ? totalPages : 1;
    const bounded = Math.max(1, Math.min(nextPage, safeTotalPages));
    applyFiltersAndUrl({ ...filters, page: bounded });
    window.scrollTo({ top: 0, behavior: 'smooth' });
  };

  const handleResetFilters = () => {
    lastAppliedUrl.current = '';
    setFilters({});
    setSearchParams({});
  };

  const handleRemoveFilter = (key: keyof FilterState) => {
    const next = { ...filters, page: 1 };
    delete next[key];
    applyFiltersAndUrl(next);
  };

  const handleSaveSearch = async () => {
    if (!saveName.trim()) return;
    try {
      await savedSearchesService.save({
        name: saveName.trim(),
        ...filters,
        emailAlertsEnabled: saveAlerts,
      });
      setShowSaveModal(false);
      setSaveName('');
      setSaveAlerts(false);
    } catch (err) {
      console.error("Error saving search:", err);
    }
  };

  const handleAiSearchComplete = (result: AiSearchInterpretation) => {
    if (result && result.parsedFilter) {
      const nextFilters: FilterState = {
        ...filters,
        ...(result.parsedFilter.propertyTypeId !== undefined && { propertyTypeId: result.parsedFilter.propertyTypeId }),
        ...(result.parsedFilter.saleTypeId !== undefined && { saleTypeId: result.parsedFilter.saleTypeId }),
        ...(result.parsedFilter.provinceId !== undefined && { provinceId: result.parsedFilter.provinceId }),
        ...(result.parsedFilter.municipalityId !== undefined && { municipalityId: result.parsedFilter.municipalityId }),
        ...(result.parsedFilter.sector && { sector: result.parsedFilter.sector }),
        ...(result.parsedFilter.minRooms !== undefined && { minRooms: result.parsedFilter.minRooms }),
        ...(result.parsedFilter.minBathrooms !== undefined && { minBathrooms: result.parsedFilter.minBathrooms }),
        ...(result.parsedFilter.minPrice !== undefined && { minPrice: result.parsedFilter.minPrice }),
        ...(result.parsedFilter.maxPrice !== undefined && { maxPrice: result.parsedFilter.maxPrice }),
        ...(result.parsedFilter.onlyWithVirtualTour !== undefined && { onlyWithVirtualTour: result.parsedFilter.onlyWithVirtualTour }),
        ...(result.parsedFilter.onlyFinanciable !== undefined && { onlyFinanciable: result.parsedFilter.onlyFinanciable }),
        ...(result.parsedFilter.onlyFeatured !== undefined && { onlyFeatured: result.parsedFilter.onlyFeatured }),
        ...(result.parsedFilter.improvementIds && result.parsedFilter.improvementIds.length > 0 && { improvementIds: result.parsedFilter.improvementIds }),
      };
      handleFilterChange(nextFilters);
    }
  };

  const sortedProperties = [...properties].sort((a, b) => {
    if (sortBy === 'price-asc') return a.price - b.price;
    if (sortBy === 'price-desc') return b.price - a.price;
    if (sortBy === 'bedrooms-desc') return (b.bedrooms ?? b.rooms ?? 0) - (a.bedrooms ?? a.rooms ?? 0);
    if (sortBy === 'featured') return (b.isFeatured ? 1 : 0) - (a.isFeatured ? 1 : 0);
    return b.id.localeCompare(a.id);
  });

  const currentPage = filters.page && filters.page >= 1 ? filters.page : 1;

  const activeFilters = Object.entries(filters).filter(
    ([k, v]) => v !== undefined && v !== '' && v !== null && v !== false && !['userLat', 'userLng', 'page', 'pageSize'].includes(k)
  );

  const getFilterDisplayValue = (key: string, value: unknown): string => {
    if (typeof value === 'boolean') return '';
    if (key === 'propertyTypeId') {
      const pt = propertyTypes.find((t) => t.id === Number(value));
      return pt ? pt.name : String(value);
    }
    if (key === 'saleTypeId') {
      const st = saleTypes.find((s) => s.id === Number(value));
      return st ? st.name : String(value);
    }
    if (key === 'minPrice') return `>= RD$ ${Number(value).toLocaleString()}`;
    if (key === 'maxPrice') return `<= RD$ ${Number(value).toLocaleString()}`;
    if (key === 'minRooms') return `${value}+ habs`;
    if (key === 'minBathrooms') return `${value}+ baños`;
    if (key === 'minSizeInMeters') return `>= ${value} m²`;
    if (key === 'maxSizeInMeters') return `<= ${value} m²`;
    if (Array.isArray(value)) return `${value.length} seleccionadas`;
    return String(value);
  };

  return (
    <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-8">

      <div className="bg-navy-950 text-white rounded-3xl p-6 sm:p-10 relative overflow-hidden shadow-xl space-y-6">
        <div className="relative z-10 max-w-2xl space-y-2">
          <span className="text-brand-400 font-extrabold text-xs uppercase tracking-widest">
            {t('catalog.badge', 'Catálogo Oficial de Inmuebles')}
          </span>
          <h1 className="text-2xl sm:text-4xl font-extrabold tracking-tight">
            {t('catalog.title', 'Propiedades Exclusivas en RD$')}
          </h1>
          <p className="text-xs sm:text-sm text-slate-300">
            {t('catalog.subtitle', 'Filtra por tipo, ubicación, amenidades, habitaciones y rango de precios con cálculo hipotecario en tiempo real.')}
          </p>
        </div>

        {/* AI Conversational Search Bar */}
        <div className="relative z-10 pt-2">
          <AiSearchBar
            variant="hero"
            onSearchComplete={handleAiSearchComplete}
            placeholder={t('ai.placeholder', "Pregúntale a la IA: Ej. 'Apartamento de 3 habitaciones en Bella Vista con balcón por menos de 8M'...")}
          />
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-4 gap-8">

        <div className="lg:col-span-1">
          <div className="sticky top-24">
            <PropertyFilter
              filters={filters}
              onChange={handleFilterChange}
              onReset={handleResetFilters}
              propertyTypes={propertyTypes}
              saleTypes={saleTypes}
            />
          </div>
        </div>

        <div className="lg:col-span-3 space-y-6">

          {/* Active Filter Tags */}
          {activeFilters.length > 0 && (
            <div className="flex flex-wrap items-center gap-2">
              <span className="text-xs font-bold text-slate-500 dark:text-slate-400">{t('catalog.activeFilters', 'Filtros activos:')}</span>
              {activeFilters.map(([key, value]) => {
                const label = FILTER_LABELS[key] || key;
                const display = getFilterDisplayValue(key, value);
                return (
                  <span
                    key={key}
                    className="inline-flex items-center gap-1.5 px-3 py-1 text-xs font-semibold bg-slate-100 dark:bg-slate-800 text-slate-700 dark:text-slate-200 rounded-full border border-slate-200 dark:border-slate-700 shadow-xs"
                  >
                    <span>{label}{display ? `: ${display}` : ''}</span>
                    <button
                      type="button"
                      onClick={() => handleRemoveFilter(key as keyof FilterState)}
                      className="text-slate-400 hover:text-rose-500 dark:text-slate-400 dark:hover:text-rose-400 p-0.5 rounded-full transition-colors cursor-pointer"
                      title="Eliminar filtro"
                    >
                      <X className="w-3.5 h-3.5" />
                    </button>
                  </span>
                );
              })}
              <button
                type="button"
                onClick={handleResetFilters}
                className="text-xs font-bold text-rose-500 dark:text-rose-400 hover:text-rose-700 dark:hover:text-rose-300 ml-1 cursor-pointer transition-colors"
              >
                {t('catalog.clearAll', 'Limpiar todo')}
              </button>
            </div>
          )}

          {/* Controls Bar */}
          <div className="bg-white dark:bg-slate-900 rounded-2xl p-4 border border-slate-200 dark:border-slate-800 shadow-xs flex flex-wrap items-center justify-between gap-4 text-xs font-semibold text-slate-700 dark:text-slate-200">
            <div className="flex items-center gap-2">
              <SlidersHorizontal className="w-4 h-4 text-brand-600 dark:text-brand-400" />
              <span>
                {t('catalog.showing', 'Mostrando')} <strong>{sortedProperties.length}</strong>{' '}
                {totalCount > sortedProperties.length
                  ? `de ${totalCount} `
                  : ''}
                {t('catalog.properties', 'inmuebles')}
              </span>
            </div>

            <div className="flex items-center gap-3">
              {isAuthenticated && isClient && (
                <button
                  onClick={() => setShowSaveModal(true)}
                  className="flex items-center gap-1.5 px-3 py-1.5 text-xs font-bold text-brand-600 dark:text-brand-400 border border-brand-200 dark:border-brand-800 rounded-lg hover:bg-brand-50 dark:hover:bg-slate-800 transition-colors cursor-pointer"
                >
                  <BookmarkPlus className="w-3.5 h-3.5" />
                  {t('catalog.saveSearch', 'Guardar Búsqueda')}
                </button>
              )}

              <div className="flex items-center gap-1.5">
                <ArrowUpDown className="w-3.5 h-3.5 text-slate-400" />
                <select
                  value={sortBy}
                  onChange={(e) => setSortBy(e.target.value)}
                  className="px-2.5 py-1.5 rounded-lg border border-slate-200 dark:border-slate-700 text-xs font-medium focus:ring-2 focus:ring-brand-500 bg-white dark:bg-slate-800 text-slate-900 dark:text-white cursor-pointer"
                >
                  <option value="featured">{t('catalog.sortFeatured', 'Destacadas Primero')}</option>
                  <option value="price-asc">{t('catalog.sortPriceAsc', 'Precio: Menor a Mayor')}</option>
                  <option value="price-desc">{t('catalog.sortPriceDesc', 'Precio: Mayor a Menor')}</option>
                  <option value="bedrooms-desc">{t('catalog.sortBedrooms', 'Más Habitaciones')}</option>
                  <option value="recent">{t('catalog.sortRecent', 'Más Recientes')}</option>
                </select>
              </div>

              <div className="flex border border-slate-200 dark:border-slate-700 rounded-lg overflow-hidden">
                <button
                  onClick={() => setViewMode('grid')}
                  className={`p-1.5 cursor-pointer ${viewMode === 'grid' ? 'bg-slate-100 dark:bg-slate-800 text-brand-600 dark:text-brand-400' : 'text-slate-400 hover:text-slate-700 dark:hover:text-slate-200'}`}
                >
                  <LayoutGrid className="w-4 h-4" />
                </button>
                <button
                  onClick={() => setViewMode('list')}
                  className={`p-1.5 cursor-pointer ${viewMode === 'list' ? 'bg-slate-100 dark:bg-slate-800 text-brand-600 dark:text-brand-400' : 'text-slate-400 hover:text-slate-700 dark:hover:text-slate-200'}`}
                >
                  <List className="w-4 h-4" />
                </button>
              </div>
            </div>
          </div>

          {isLoading ? (
            <Loader text={t('catalog.loading', 'Consultando catálogo en vivo...')} />
          ) : sortedProperties.length === 0 ? (
            <div className="bg-white dark:bg-slate-900 rounded-3xl p-12 text-center border border-slate-200 dark:border-slate-800 space-y-4">
              <div className="w-16 h-16 rounded-full bg-slate-100 dark:bg-slate-800 text-slate-400 dark:text-slate-500 flex items-center justify-center mx-auto">
                <SlidersHorizontal className="w-8 h-8" />
              </div>
              <h3 className="text-base font-bold text-slate-800 dark:text-white">
                {t('catalog.emptyTitle', 'No se encontraron propiedades con los filtros seleccionados')}
              </h3>
              <p className="text-xs text-slate-500 dark:text-slate-400 max-w-md mx-auto">
                {t('catalog.emptyDesc', 'Intenta ajustar los criterios de búsqueda, ampliar el rango de precios en RD$ o limpiar los filtros.')}
              </p>
              <button
                onClick={handleResetFilters}
                className="px-5 py-2 bg-brand-600 text-white font-bold text-xs rounded-xl shadow-md cursor-pointer"
              >
                {t('catalog.clearFilters', 'Limpiar Filtros')}
              </button>
            </div>
          ) : (
            <>
              <div className={viewMode === 'grid' ? 'grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6' : 'space-y-4'}>
                {sortedProperties.map((prop) => (
                  <PropertyCard
                    key={prop.id}
                    property={prop}
                    isFavoriteInitial={favoriteIds.has(prop.id)}
                  />
                ))}
              </div>

              {totalPages > 1 && (
                <div className="flex items-center justify-center gap-3 pt-4">
                  <button
                    type="button"
                    disabled={currentPage <= 1}
                    onClick={() => handlePageChange(currentPage - 1)}
                    className="px-4 py-2 text-xs font-bold rounded-xl border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-900 text-slate-700 dark:text-slate-200 hover:bg-slate-50 dark:hover:bg-slate-800 disabled:opacity-40 cursor-pointer disabled:cursor-not-allowed"
                  >
                    Anterior
                  </button>
                  <span className="text-xs font-bold text-slate-600 dark:text-slate-300">
                    Página {currentPage} de {totalPages}
                  </span>
                  <button
                    type="button"
                    disabled={currentPage >= totalPages}
                    onClick={() => handlePageChange(currentPage + 1)}
                    className="px-4 py-2 text-xs font-bold rounded-xl border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-900 text-slate-700 dark:text-slate-200 hover:bg-slate-50 dark:hover:bg-slate-800 disabled:opacity-40 cursor-pointer disabled:cursor-not-allowed"
                  >
                    Siguiente
                  </button>
                </div>
              )}
            </>
          )}
        </div>
      </div>

      {/* Save Search Modal */}
      {showSaveModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 backdrop-blur-sm">
          <div className="bg-white dark:bg-slate-900 rounded-2xl p-6 w-full max-w-md shadow-2xl space-y-4 border border-slate-200 dark:border-slate-800">
            <h3 className="text-base font-bold text-slate-900 dark:text-white">{t('catalog.modalTitle', 'Guardar Búsqueda')}</h3>
            <input
              type="text"
              placeholder={t('catalog.modalPlaceholder', 'Nombre de la búsqueda')}
              value={saveName}
              onChange={(e) => setSaveName(e.target.value)}
              className="w-full px-3 py-2 text-sm rounded-xl border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-800 text-slate-900 dark:text-white focus:outline-none focus:ring-2 focus:ring-brand-500/20 focus:border-brand-500"
            />
            <label className="flex items-center gap-2 cursor-pointer select-none">
              <input
                type="checkbox"
                checked={saveAlerts}
                onChange={(e) => setSaveAlerts(e.target.checked)}
                className="w-4 h-4 rounded text-brand-600 dark:border-slate-600"
              />
              <span className="text-xs font-semibold text-slate-700 dark:text-slate-300">{t('catalog.modalEmailAlerts', 'Recibir alertas por correo')}</span>
            </label>
            <div className="flex gap-3 pt-2">
              <button
                onClick={() => { setShowSaveModal(false); setSaveName(''); setSaveAlerts(false); }}
                className="flex-1 px-4 py-2 text-xs font-bold text-slate-600 dark:text-slate-300 border border-slate-200 dark:border-slate-700 rounded-xl hover:bg-slate-50 dark:hover:bg-slate-800 cursor-pointer"
              >
                {t('catalog.cancel', 'Cancelar')}
              </button>
              <button
                onClick={handleSaveSearch}
                disabled={!saveName.trim()}
                className="flex-1 px-4 py-2 text-xs font-bold text-white bg-brand-600 rounded-xl hover:bg-brand-500 disabled:opacity-50 cursor-pointer"
              >
                {t('catalog.save', 'Guardar')}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
};
