import React from 'react';
import { Upload, Trash2, Plus } from 'lucide-react';

interface PropertyPhotoUploadSectionProps {
  previews: string[];
  maxPhotos: number;
  title: string;
  subtitle?: string;
  countLabel: string;
  addLabel: string;
  coverBadgeLabel?: string;
  deleteTitle?: string;
  accent?: 'brand' | 'amber';
  onFileSelect: (e: React.ChangeEvent<HTMLInputElement>) => void;
  onRemoveFile: (index: number) => void;
}

export const PropertyPhotoUploadSection: React.FC<PropertyPhotoUploadSectionProps> = ({
  previews,
  maxPhotos,
  title,
  subtitle,
  countLabel,
  addLabel,
  coverBadgeLabel,
  deleteTitle,
  accent = 'brand',
  onFileSelect,
  onRemoveFile,
}) => {
  const iconClass = accent === 'amber' ? 'w-5 h-5 text-amber-500' : 'w-5 h-5 text-brand-600 dark:text-brand-400';
  const dropzoneHoverClass =
    accent === 'amber'
      ? 'hover:border-amber-500 bg-slate-50 hover:bg-amber-50/50 text-slate-500 hover:text-amber-600'
      : 'hover:border-brand-500 bg-slate-50 dark:bg-slate-800 hover:bg-brand-50/50 dark:hover:bg-brand-950/30 text-slate-500 dark:text-slate-400 hover:text-brand-600 dark:hover:text-brand-400';

  return (
    <div className="bg-white dark:bg-slate-900 p-6 sm:p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xs space-y-4">
      <div className="flex justify-between items-center">
        <div>
          <h3 className="font-bold text-base text-slate-900 dark:text-white flex items-center gap-2">
            <Upload className={iconClass} />
            {title}
          </h3>
          {subtitle && (
            <p className="text-xs text-slate-500 dark:text-slate-400">{subtitle}</p>
          )}
        </div>
        <span className="text-xs font-mono font-bold bg-slate-100 dark:bg-slate-800 px-3 py-1 rounded-full text-slate-700 dark:text-slate-300">
          {countLabel}
        </span>
      </div>

      <div className={`grid grid-cols-2 sm:grid-cols-4 ${maxPhotos >= 15 ? 'md:grid-cols-5' : ''} gap-3 pt-2`}>
        {previews.map((url, idx) => (
          <div key={idx} className="relative aspect-square rounded-2xl overflow-hidden border border-slate-200 dark:border-slate-700 group bg-slate-100 dark:bg-slate-800">
            <img src={url} alt="" className="w-full h-full object-cover" />
            <button
              type="button"
              onClick={() => onRemoveFile(idx)}
              className="absolute top-1.5 right-1.5 p-1.5 bg-black/60 hover:bg-rose-600 text-white rounded-lg transition-colors shadow-sm"
              title={deleteTitle}
            >
              <Trash2 className="w-3.5 h-3.5" />
            </button>
            {coverBadgeLabel && idx === 0 && (
              <span className="absolute bottom-1.5 left-1.5 text-[9px] font-extrabold uppercase bg-brand-600 text-white px-2 py-0.5 rounded shadow-sm">
                {coverBadgeLabel}
              </span>
            )}
          </div>
        ))}

        {previews.length < maxPhotos && (
          <label className={`aspect-square rounded-2xl border-2 border-dashed border-slate-300 dark:border-slate-700 flex flex-col items-center justify-center cursor-pointer transition-all text-center p-2 ${dropzoneHoverClass}`}>
            <Plus className="w-6 h-6 mb-1" />
            <span className="text-[11px] font-bold">{addLabel}</span>
            <input type="file" multiple accept="image/*" onChange={onFileSelect} className="hidden" />
          </label>
        )}
      </div>
    </div>
  );
};
