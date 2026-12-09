import React from 'react';
import { LayoutGrid, List, SlidersHorizontal, ArrowUpDown, BookmarkPlus, X } from 'lucide-react';
import type { FilterState, PropertyType, SaleType } from '../../../types';
import { FILTER_LABELS, getFilterDisplayValue } from './catalogFilterUtils';

interface CatalogToolbarProps {
  activeFilters: [string, unknown][];
  propertyTypes: PropertyType[];
  saleTypes: SaleType[];
  shownCount: number;
  totalCount: number;
  isClientAuthenticated: boolean;
  sortBy: string;
  viewMode: 'grid' | 'list';
  t: (key: string, fallback?: string) => string;
  onRemoveFilter: (key: keyof FilterState) => void;
  onResetFilters: () => void;
  onOpenSaveModal: () => void;
  onSortChange: (val: string) => void;
  onViewModeChange: (mode: 'grid' | 'list') => void;
}

export const CatalogToolbar: React.FC<CatalogToolbarProps> = ({
  activeFilters,
  propertyTypes,
  saleTypes,
  shownCount,
  totalCount,
  isClientAuthenticated,
  sortBy,
  viewMode,
  t,
  onRemoveFilter,
  onResetFilters,
  onOpenSaveModal,
  onSortChange,
  onViewModeChange,
}) => (
  <>
    {activeFilters.length > 0 && (
      <div className="flex flex-wrap items-center gap-2">
        <span className="text-xs font-bold text-slate-500 dark:text-slate-400">{t('catalog.activeFilters', 'Filtros activos:')}</span>
        {activeFilters.map(([key, value]) => {
          const label = FILTER_LABELS[key] || key;
          const display = getFilterDisplayValue(key, value, propertyTypes, saleTypes);
          return (
            <span
              key={key}
              className="inline-flex items-center gap-1.5 px-3 py-1 text-xs font-semibold bg-slate-100 dark:bg-slate-800 text-slate-700 dark:text-slate-200 rounded-full border border-slate-200 dark:border-slate-700 shadow-xs"
            >
              <span>{label}{display ? `: ${display}` : ''}</span>
              <button
                type="button"
                onClick={() => onRemoveFilter(key as keyof FilterState)}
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
          onClick={onResetFilters}
          className="text-xs font-bold text-rose-500 dark:text-rose-400 hover:text-rose-700 dark:hover:text-rose-300 ml-1 cursor-pointer transition-colors"
        >
          {t('catalog.clearAll', 'Limpiar todo')}
        </button>
      </div>
    )}

    <div className="bg-white dark:bg-slate-900 rounded-2xl p-4 border border-slate-200 dark:border-slate-800 shadow-xs flex flex-wrap items-center justify-between gap-4 text-xs font-semibold text-slate-700 dark:text-slate-200">
      <div className="flex items-center gap-2">
        <SlidersHorizontal className="w-4 h-4 text-brand-600 dark:text-brand-400" />
        <span>
          {t('catalog.showing', 'Mostrando')} <strong>{shownCount}</strong>{' '}
          {totalCount > shownCount ? `de ${totalCount} ` : ''}
          {t('catalog.properties', 'inmuebles')}
        </span>
      </div>

      <div className="flex items-center gap-3">
        {isClientAuthenticated && (
          <button
            onClick={onOpenSaveModal}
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
            onChange={(e) => onSortChange(e.target.value)}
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
            onClick={() => onViewModeChange('grid')}
            className={`p-1.5 cursor-pointer ${viewMode === 'grid' ? 'bg-slate-100 dark:bg-slate-800 text-brand-600 dark:text-brand-400' : 'text-slate-400 hover:text-slate-700 dark:hover:text-slate-200'}`}
          >
            <LayoutGrid className="w-4 h-4" />
          </button>
          <button
            onClick={() => onViewModeChange('list')}
            className={`p-1.5 cursor-pointer ${viewMode === 'list' ? 'bg-slate-100 dark:bg-slate-800 text-brand-600 dark:text-brand-400' : 'text-slate-400 hover:text-slate-700 dark:hover:text-slate-200'}`}
          >
            <List className="w-4 h-4" />
          </button>
        </div>
      </div>
    </div>
  </>
);
