import React from 'react';
import { SlidersHorizontal } from 'lucide-react';
import type { Property } from '../../../types';
import { PropertyCard } from '../PropertyCard';

interface CatalogGridSectionProps {
  properties: Property[];
  favoriteIds: Set<string>;
  viewMode: 'grid' | 'list';
  currentPage: number;
  totalPages: number;
  t: (key: string, fallback?: string) => string;
  onResetFilters: () => void;
  onPageChange: (page: number) => void;
}

export const CatalogGridSection: React.FC<CatalogGridSectionProps> = ({
  properties,
  favoriteIds,
  viewMode,
  currentPage,
  totalPages,
  t,
  onResetFilters,
  onPageChange,
}) => {
  if (properties.length === 0) {
    return (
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
        <button onClick={onResetFilters} className="px-5 py-2 bg-brand-600 text-white font-bold text-xs rounded-xl shadow-md cursor-pointer">
          {t('catalog.clearFilters', 'Limpiar Filtros')}
        </button>
      </div>
    );
  }

  return (
    <>
      <div className={viewMode === 'grid' ? 'grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-6' : 'space-y-4'}>
        {properties.map((prop) => (
          <PropertyCard key={prop.id} property={prop} isFavoriteInitial={favoriteIds.has(prop.id)} />
        ))}
      </div>

      {totalPages > 1 && (
        <div className="flex items-center justify-center gap-3 pt-4">
          <button
            type="button"
            disabled={currentPage <= 1}
            onClick={() => onPageChange(currentPage - 1)}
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
            onClick={() => onPageChange(currentPage + 1)}
            className="px-4 py-2 text-xs font-bold rounded-xl border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-900 text-slate-700 dark:text-slate-200 hover:bg-slate-50 dark:hover:bg-slate-800 disabled:opacity-40 cursor-pointer disabled:cursor-not-allowed"
          >
            Siguiente
          </button>
        </div>
      )}
    </>
  );
};
