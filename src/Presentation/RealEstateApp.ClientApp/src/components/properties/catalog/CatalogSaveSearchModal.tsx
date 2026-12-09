import React from 'react';

interface CatalogSaveSearchModalProps {
  isOpen: boolean;
  saveName: string;
  saveAlerts: boolean;
  t: (key: string, fallback?: string) => string;
  onNameChange: (val: string) => void;
  onAlertsChange: (val: boolean) => void;
  onCancel: () => void;
  onSave: () => void;
}

export const CatalogSaveSearchModal: React.FC<CatalogSaveSearchModalProps> = ({
  isOpen,
  saveName,
  saveAlerts,
  t,
  onNameChange,
  onAlertsChange,
  onCancel,
  onSave,
}) => {
  if (!isOpen) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 backdrop-blur-sm">
      <div className="bg-white dark:bg-slate-900 rounded-2xl p-6 w-full max-w-md shadow-2xl space-y-4 border border-slate-200 dark:border-slate-800">
        <h3 className="text-base font-bold text-slate-900 dark:text-white">{t('catalog.modalTitle', 'Guardar Búsqueda')}</h3>
        <input
          type="text"
          placeholder={t('catalog.modalPlaceholder', 'Nombre de la búsqueda')}
          value={saveName}
          onChange={(e) => onNameChange(e.target.value)}
          className="w-full px-3 py-2 text-sm rounded-xl border border-slate-200 dark:border-slate-700 bg-white dark:bg-slate-800 text-slate-900 dark:text-white focus:outline-none focus:ring-2 focus:ring-brand-500/20 focus:border-brand-500"
        />
        <label className="flex items-center gap-2 cursor-pointer select-none">
          <input
            type="checkbox"
            checked={saveAlerts}
            onChange={(e) => onAlertsChange(e.target.checked)}
            className="w-4 h-4 rounded text-brand-600 dark:border-slate-600"
          />
          <span className="text-xs font-semibold text-slate-700 dark:text-slate-300">{t('catalog.modalEmailAlerts', 'Recibir alertas por correo')}</span>
        </label>
        <div className="flex gap-3 pt-2">
          <button
            onClick={onCancel}
            className="flex-1 px-4 py-2 text-xs font-bold text-slate-600 dark:text-slate-300 border border-slate-200 dark:border-slate-700 rounded-xl hover:bg-slate-50 dark:hover:bg-slate-800 cursor-pointer"
          >
            {t('catalog.cancel', 'Cancelar')}
          </button>
          <button
            onClick={onSave}
            disabled={!saveName.trim()}
            className="flex-1 px-4 py-2 text-xs font-bold text-white bg-brand-600 rounded-xl hover:bg-brand-500 disabled:opacity-50 cursor-pointer"
          >
            {t('catalog.save', 'Guardar')}
          </button>
        </div>
      </div>
    </div>
  );
};
