import React from 'react';
import { Sparkles, Check } from 'lucide-react';
import type { Improvement } from '../../../types';

interface PropertyAmenitiesSectionProps {
  title: string;
  improvements: Improvement[];
  selectedIds: number[];
  accent?: 'brand' | 'amber';
  onToggle: (id: number) => void;
}

export const PropertyAmenitiesSection: React.FC<PropertyAmenitiesSectionProps> = ({
  title,
  improvements,
  selectedIds,
  accent = 'brand',
  onToggle,
}) => {
  const iconClass = accent === 'amber' ? 'w-5 h-5 text-amber-500' : 'w-5 h-5 text-brand-600 dark:text-brand-400';
  const activeButtonClass =
    accent === 'amber'
      ? 'bg-amber-50 border-amber-500 text-amber-900 font-bold'
      : 'bg-brand-50 dark:bg-brand-950/40 border-brand-500 text-brand-900 dark:text-brand-300 shadow-2xs font-bold';
  const activeBoxClass = accent === 'amber' ? 'bg-amber-500' : 'bg-brand-600';

  return (
    <div className="bg-white dark:bg-slate-900 p-6 sm:p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xs space-y-4">
      <div className="flex items-center gap-2">
        <Sparkles className={iconClass} />
        <h3 className="font-bold text-base text-slate-900 dark:text-white">{title}</h3>
      </div>
      <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 gap-3 pt-2">
        {improvements.map((imp) => {
          const isSelected = selectedIds.includes(imp.id);
          return (
            <button
              type="button"
              key={imp.id}
              onClick={() => onToggle(imp.id)}
              className={`flex items-center gap-2 p-3 rounded-2xl border text-xs font-semibold text-left transition-all ${
                isSelected
                  ? activeButtonClass
                  : 'bg-slate-50/50 dark:bg-slate-800/50 border-slate-200 dark:border-slate-700 text-slate-600 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800'
              }`}
            >
              <div className={`w-4 h-4 rounded flex items-center justify-center text-white ${isSelected ? activeBoxClass : 'border border-slate-300 dark:border-slate-600'}`}>
                {isSelected && <Check className="w-3 h-3" />}
              </div>
              <span className="truncate">{imp.name}</span>
            </button>
          );
        })}
      </div>
    </div>
  );
};
