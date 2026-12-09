import React, { useState, useEffect, useRef } from 'react';
import { useSearchParams } from 'react-router-dom';
import { Property, PropertyType, SaleType, FilterState, AiSearchInterpretation } from '../../types';
import { propertiesService, catalogsService, favoritesService, savedSearchesService } from '../../api/services';
import { PropertyFilter } from '../../components/properties/PropertyFilter';
import { AiSearchBar } from '../../components/properties/AiSearchBar';
import { Loader } from '../../components/common/Loader';
import { useAuth } from '../../context/AuthContext';
import { useLanguage } from '../../context/LanguageContext';
import { logger } from '../../utils/logger';
import { CATALOG_PAGE_SIZE, readFiltersFromURL, writeFiltersToURL } from '../../components/properties/catalog/catalogFilterUtils';
import { CatalogToolbar } from '../../components/properties/catalog/CatalogToolbar';
import { CatalogGridSection } from '../../components/properties/catalog/CatalogGridSection';
import { CatalogSaveSearchModal } from '../../components/properties/catalog/CatalogSaveSearchModal';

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
          if (k === 'page' || k === 'pageSize' || v === undefined || v === '' || v === null || v === false) return;
          cleanParams[Array.isArray(v) ? 'ImprovementIds' : k] = Array.isArray(v) ? v.map(String) : v;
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
            if (isMounted) setFavoriteIds(new Set(favs.map((f) => f.propertyId)));
          } catch {
            // ignore
          }
        }
      } catch (err) {
        logger.error('Error loading catalog:', err);
      } finally {
        if (isMounted) setIsLoading(false);
      }
    };
    fetchCatalogData();
    return () => { isMounted = false; };
  }, [filters, isAuthenticated, isClient]);

  const applyFiltersAndUrl = (nextFilters: FilterState) => {
    const nextParams = writeFiltersToURL(nextFilters);
    lastAppliedUrl.current = nextParams.toString();
    setFilters(nextFilters);
    setSearchParams(nextParams);
  };

  const handleFilterChange = (newFilters: FilterState) => applyFiltersAndUrl({ ...newFilters, page: 1 });

  const handlePageChange = (nextPage: number) => {
    const bounded = Math.max(1, Math.min(nextPage, totalPages > 0 ? totalPages : 1));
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
      await savedSearchesService.save({ name: saveName.trim(), ...filters, emailAlertsEnabled: saveAlerts });
      setShowSaveModal(false);
      setSaveName('');
      setSaveAlerts(false);
    } catch (err) {
      logger.error('Error saving search:', err);
    }
  };

  const handleAiSearchComplete = (result: AiSearchInterpretation) => {
    if (!result?.parsedFilter) return;
    const p = result.parsedFilter;
    handleFilterChange({
      ...filters,
      ...(p.propertyTypeId !== undefined && { propertyTypeId: p.propertyTypeId }),
      ...(p.saleTypeId !== undefined && { saleTypeId: p.saleTypeId }),
      ...(p.provinceId !== undefined && { provinceId: p.provinceId }),
      ...(p.municipalityId !== undefined && { municipalityId: p.municipalityId }),
      ...(p.sector && { sector: p.sector }),
      ...(p.minRooms !== undefined && { minRooms: p.minRooms }),
      ...(p.minBathrooms !== undefined && { minBathrooms: p.minBathrooms }),
      ...(p.minPrice !== undefined && { minPrice: p.minPrice }),
      ...(p.maxPrice !== undefined && { maxPrice: p.maxPrice }),
      ...(p.onlyWithVirtualTour !== undefined && { onlyWithVirtualTour: p.onlyWithVirtualTour }),
      ...(p.onlyFinanciable !== undefined && { onlyFinanciable: p.onlyFinanciable }),
      ...(p.onlyFeatured !== undefined && { onlyFeatured: p.onlyFeatured }),
      ...(p.improvementIds && p.improvementIds.length > 0 && { improvementIds: p.improvementIds }),
    });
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
    ([k, v]) => v !== undefined && v !== '' && v !== null && v !== false && !['userLat', 'userLng', 'page', 'pageSize'].includes(k),
  );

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
            <PropertyFilter filters={filters} onChange={handleFilterChange} onReset={handleResetFilters} propertyTypes={propertyTypes} saleTypes={saleTypes} />
          </div>
        </div>

        <div className="lg:col-span-3 space-y-6">
          <CatalogToolbar
            activeFilters={activeFilters}
            propertyTypes={propertyTypes}
            saleTypes={saleTypes}
            shownCount={sortedProperties.length}
            totalCount={totalCount}
            isClientAuthenticated={isAuthenticated && isClient}
            sortBy={sortBy}
            viewMode={viewMode}
            t={t}
            onRemoveFilter={handleRemoveFilter}
            onResetFilters={handleResetFilters}
            onOpenSaveModal={() => setShowSaveModal(true)}
            onSortChange={setSortBy}
            onViewModeChange={setViewMode}
          />

          {isLoading ? (
            <Loader text={t('catalog.loading', 'Consultando catálogo en vivo...')} />
          ) : (
            <CatalogGridSection
              properties={sortedProperties}
              favoriteIds={favoriteIds}
              viewMode={viewMode}
              currentPage={currentPage}
              totalPages={totalPages}
              t={t}
              onResetFilters={handleResetFilters}
              onPageChange={handlePageChange}
            />
          )}
        </div>
      </div>

      <CatalogSaveSearchModal
        isOpen={showSaveModal}
        saveName={saveName}
        saveAlerts={saveAlerts}
        t={t}
        onNameChange={setSaveName}
        onAlertsChange={setSaveAlerts}
        onCancel={() => { setShowSaveModal(false); setSaveName(''); setSaveAlerts(false); }}
        onSave={handleSaveSearch}
      />
    </div>
  );
};
