import React from 'react';
import { Bed, Bath, Maximize2, MapPin, Sparkles, Check } from 'lucide-react';
import type { Property, PriceHistory } from '../../../types';
import { Badge } from '../../common/Badge';
import { PriceHistoryChart } from '../PriceHistoryChart';
import { VirtualTourEmbed } from '../VirtualTourEmbed';
import { VideoPlayer } from '../VideoPlayer';
import { MortgageCalculator } from '../../simulator/MortgageCalculator';

interface PropertyOverviewColumnProps {
  property: Property;
  priceHistory: PriceHistory[];
  formattedPrice: string;
}

export const PropertyOverviewColumn: React.FC<PropertyOverviewColumnProps> = ({
  property,
  priceHistory,
  formattedPrice,
}) => (
  <div className="lg:col-span-2 space-y-8">
    <div className="bg-white dark:bg-slate-900 rounded-3xl p-6 sm:p-8 border border-slate-200 dark:border-slate-800 space-y-4 shadow-xs">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="flex items-center gap-2">
          <Badge status={property.status} />
          <span className="text-xs font-extrabold px-3 py-1 bg-brand-50 dark:bg-slate-800 text-brand-700 dark:text-brand-400 rounded-full border border-brand-200/60 dark:border-slate-700 uppercase tracking-wider">
            {property.propertyTypeName || 'Inmueble'}
          </span>
          <span className="text-xs font-extrabold px-3 py-1 bg-indigo-50 dark:bg-slate-800 text-indigo-700 dark:text-indigo-400 rounded-full border border-indigo-200/60 dark:border-slate-700 uppercase tracking-wider">
            {property.saleTypeName || 'Venta'}
          </span>
        </div>
        <span className="font-mono text-xs font-bold text-slate-500 dark:text-slate-400 bg-slate-100 dark:bg-slate-800 px-3 py-1 rounded-lg">
          Código: #{property.code}
        </span>
      </div>

      <div className="space-y-2">
        <p className="text-3xl sm:text-4xl font-extrabold text-slate-900 dark:text-slate-100 tracking-tight font-mono text-emerald-600 dark:text-emerald-400">
          {formattedPrice}
        </p>
        <div className="flex items-center gap-1.5 text-xs sm:text-sm text-slate-500 dark:text-slate-400 font-medium">
          <MapPin className="w-4 h-4 text-brand-600 shrink-0" />
          <span>
            {property.provinceName ? `${property.provinceName}, ${property.municipalityName || ''} - ${property.sector || 'RD'}` : 'República Dominicana'}
          </span>
        </div>
      </div>

      <div className="grid grid-cols-3 gap-4 pt-4 border-t border-slate-100 dark:border-slate-800 text-center">
        <div className="p-3 bg-slate-50 dark:bg-slate-800/60 rounded-2xl">
          <Bed className="w-5 h-5 text-brand-600 mx-auto mb-1" />
          <span className="text-base font-extrabold text-slate-800 dark:text-slate-200">{property.bedrooms ?? property.rooms ?? 0}</span>
          <p className="text-[11px] text-slate-500 dark:text-slate-400 uppercase font-semibold">Habitaciones</p>
        </div>
        <div className="p-3 bg-slate-50 dark:bg-slate-800/60 rounded-2xl">
          <Bath className="w-5 h-5 text-brand-600 mx-auto mb-1" />
          <span className="text-base font-extrabold text-slate-800 dark:text-slate-200">{property.bathrooms}</span>
          <p className="text-[11px] text-slate-500 dark:text-slate-400 uppercase font-semibold">Baños</p>
        </div>
        <div className="p-3 bg-slate-50 dark:bg-slate-800/60 rounded-2xl">
          <Maximize2 className="w-5 h-5 text-brand-600 mx-auto mb-1" />
          <span className="text-base font-extrabold text-slate-800 dark:text-slate-200">{property.landSizeMeters ?? property.sizeInMeters ?? 0}</span>
          <p className="text-[11px] text-slate-500 dark:text-slate-400 uppercase font-semibold">Metros² (m²)</p>
        </div>
      </div>
    </div>

    <div className="bg-white dark:bg-slate-900 rounded-3xl p-6 sm:p-8 border border-slate-200 dark:border-slate-800 space-y-4 shadow-sm">
      <h3 className="font-extrabold text-lg text-slate-900 dark:text-slate-100">Descripción del Inmueble</h3>
      <p className="text-xs sm:text-sm text-slate-600 dark:text-slate-300 leading-relaxed whitespace-pre-line">
        {property.description}
      </p>
    </div>

    {property.improvements && property.improvements.length > 0 && (
      <div className="bg-white dark:bg-slate-900 rounded-3xl p-6 sm:p-8 border border-slate-200 dark:border-slate-800 space-y-4 shadow-sm">
        <div className="flex items-center gap-2">
          <Sparkles className="w-5 h-5 text-brand-600" />
          <h3 className="font-extrabold text-lg text-slate-900 dark:text-slate-100">Amenidades y Mejoras</h3>
        </div>
        <div className="grid grid-cols-2 sm:grid-cols-3 gap-3">
          {property.improvements.map((imp) => (
            <div key={imp.id} className="flex items-center gap-2 p-2.5 rounded-xl bg-slate-50 dark:bg-slate-800/60 border border-slate-100 dark:border-slate-700/60 text-xs font-semibold text-slate-700 dark:text-slate-300">
              <Check className="w-4 h-4 text-emerald-500 shrink-0" />
              <span className="truncate">{imp.name}</span>
            </div>
          ))}
        </div>
      </div>
    )}

    {(property.virtualTour360Url || property.tour360Url) && (
      <VirtualTourEmbed url={property.virtualTour360Url || property.tour360Url || ''} />
    )}

    {(property.videoTourUrl || property.videoUrl) && (
      <VideoPlayer url={property.videoTourUrl || property.videoUrl || ''} />
    )}

    {priceHistory.length > 0 && <PriceHistoryChart history={priceHistory} />}

    <MortgageCalculator initialPrice={property.price} />
  </div>
);
