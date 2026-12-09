import React from 'react';
import { Video, Compass } from 'lucide-react';

interface PropertyVirtualToursSectionProps {
  title: string;
  videoLabel: string;
  tour360Label: string;
  videoTourUrl: string;
  virtualTour360Url: string;
  onVideoChange: (val: string) => void;
  onTour360Change: (val: string) => void;
}

export const PropertyVirtualToursSection: React.FC<PropertyVirtualToursSectionProps> = ({
  title,
  videoLabel,
  tour360Label,
  videoTourUrl,
  virtualTour360Url,
  onVideoChange,
  onTour360Change,
}) => (
  <div className="bg-white dark:bg-slate-900 p-6 sm:p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xs space-y-4">
    <h3 className="font-bold text-base text-slate-900 dark:text-white">{title}</h3>

    <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
      <div>
        <label className="block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-1.5 flex items-center gap-1.5">
          <Video className="w-4 h-4 text-rose-500" />
          {videoLabel}
        </label>
        <input
          type="url"
          placeholder="https://www.youtube.com/watch?v=..."
          value={videoTourUrl}
          onChange={(e) => onVideoChange(e.target.value)}
          className="w-full px-3.5 py-2 text-xs sm:text-sm rounded-xl border border-slate-200 dark:border-slate-700 focus:ring-2 focus:ring-brand-500 bg-white dark:bg-slate-800 text-slate-900 dark:text-white"
        />
      </div>

      <div>
        <label className="block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-1.5 flex items-center gap-1.5">
          <Compass className="w-4 h-4 text-sky-500" />
          {tour360Label}
        </label>
        <input
          type="url"
          placeholder="https://my.matterport.com/show/?m=..."
          value={virtualTour360Url}
          onChange={(e) => onTour360Change(e.target.value)}
          className="w-full px-3.5 py-2 text-xs sm:text-sm rounded-xl border border-slate-200 dark:border-slate-700 focus:ring-2 focus:ring-brand-500 bg-white dark:bg-slate-800 text-slate-900 dark:text-white"
        />
      </div>
    </div>
  </div>
);
