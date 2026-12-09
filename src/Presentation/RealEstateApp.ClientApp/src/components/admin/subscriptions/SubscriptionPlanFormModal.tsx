import React from 'react';
import { X, Save } from 'lucide-react';
import type { SubscriptionPlan, SubscriptionPlanInput } from '../../../types';

interface SubscriptionPlanFormModalProps {
  editingPlan: SubscriptionPlan | null;
  editingPlanDisplayName: string;
  form: SubscriptionPlanInput;
  isSaving: boolean;
  t: (key: string, fallback?: string) => string;
  onFieldChange: (field: keyof SubscriptionPlanInput, value: string | number | boolean) => void;
  onClose: () => void;
  onSave: () => void;
}

export const SubscriptionPlanFormModal: React.FC<SubscriptionPlanFormModalProps> = ({
  editingPlan,
  editingPlanDisplayName,
  form,
  isSaving,
  t,
  onFieldChange,
  onClose,
  onSave,
}) => (
  <div className="bg-white dark:bg-slate-900 rounded-3xl border-2 border-brand-200 dark:border-brand-800 shadow-lg p-6 space-y-5">
    <div className="flex items-center justify-between">
      <h3 className="font-extrabold text-base text-slate-900 dark:text-white">
        {editingPlan ? `${t('admin.subs.editPlan', 'Editar Plan')}: ${editingPlanDisplayName}` : t('admin.subs.newPlanModal', 'Nuevo Plan de Suscripción')}
      </h3>
      <button
        onClick={onClose}
        className="p-1.5 text-slate-400 hover:text-slate-600 dark:hover:text-slate-200 hover:bg-slate-100 dark:hover:bg-slate-800 rounded-lg"
        title={t('admin.subs.close', 'Cerrar')}
      >
        <X className="w-4 h-4" />
      </button>
    </div>

    <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
      <div className="space-y-1 lg:col-span-2">
        <label className="text-[11px] font-bold text-slate-500 uppercase">{t('admin.subs.planName', 'Nombre del Plan')} *</label>
        <input
          type="text"
          value={form.name}
          onChange={(e) => onFieldChange('name', e.target.value)}
          placeholder={t('admin.subs.planNamePlaceholder', 'Ej. Profesional (Pro)')}
          className="w-full rounded-lg border border-slate-300 bg-slate-50 px-3 py-2 text-sm font-medium text-slate-800 focus:outline-none focus:ring-1 focus:ring-brand-500"
        />
      </div>
      <div className="space-y-1">
        <label className="text-[11px] font-bold text-slate-500 uppercase">{t('admin.subs.monthlyPrice', 'Precio Mensual (RD$)')} *</label>
        <input
          type="number"
          min={0}
          step={0.01}
          value={form.monthlyPrice}
          onChange={(e) => onFieldChange('monthlyPrice', parseFloat(e.target.value) || 0)}
          className="w-full rounded-lg border border-slate-300 bg-slate-50 px-3 py-2 text-sm font-mono font-bold text-slate-800 focus:outline-none focus:ring-1 focus:ring-brand-500"
        />
      </div>
      <div className="space-y-1">
        <label className="text-[11px] font-bold text-slate-500 uppercase">{t('admin.subs.salesCommission', 'Comisión por Venta (%)')}</label>
        <input
          type="number"
          min={0}
          max={100}
          step={0.25}
          value={form.commissionPercentage?.toString() ?? '5'}
          onChange={(e) => onFieldChange('commissionPercentage', parseFloat(e.target.value) || 0)}
          className="w-full rounded-lg border border-slate-300 bg-slate-50 px-3 py-2 text-sm font-mono font-bold text-slate-800 focus:outline-none focus:ring-1 focus:ring-brand-500"
        />
      </div>
      <div className="space-y-1">
        <label className="text-[11px] font-bold text-slate-500 uppercase">{t('admin.subs.maxActiveProps', 'Propiedades Activas Máx.')}</label>
        <input
          type="number"
          min={0}
          value={form.maxActiveProperties}
          onChange={(e) => onFieldChange('maxActiveProperties', parseInt(e.target.value, 10) || 0)}
          className="w-full rounded-lg border border-slate-300 bg-slate-50 px-3 py-2 text-sm font-mono font-bold text-slate-800 focus:outline-none focus:ring-1 focus:ring-brand-500"
        />
      </div>
      <div className="space-y-1">
        <label className="text-[11px] font-bold text-slate-500 uppercase">{t('admin.subs.maxFeaturedProps', 'Destacadas Máx.')}</label>
        <input
          type="number"
          min={0}
          value={form.maxFeaturedProperties}
          onChange={(e) => onFieldChange('maxFeaturedProperties', parseInt(e.target.value, 10) || 0)}
          className="w-full rounded-lg border border-slate-300 bg-slate-50 px-3 py-2 text-sm font-mono font-bold text-slate-800 focus:outline-none focus:ring-1 focus:ring-brand-500"
        />
      </div>
      <div className="space-y-1 lg:col-span-3">
        <label className="text-[11px] font-bold text-slate-500 uppercase">{t('admin.subs.description', 'Descripción')}</label>
        <textarea
          value={form.description}
          onChange={(e) => onFieldChange('description', e.target.value)}
          placeholder={t('admin.subs.descPlaceholder', 'Descripción de beneficios y alcance del plan...')}
          rows={2}
          className="w-full rounded-lg border border-slate-300 bg-slate-50 px-3 py-2 text-sm text-slate-700 focus:outline-none focus:ring-1 focus:ring-brand-500"
        />
      </div>
    </div>

    <div className="flex flex-wrap items-center gap-4">
      <label className="flex items-center gap-2 text-xs font-bold text-slate-700 cursor-pointer">
        <input type="checkbox" checked={form.allows3DTours} onChange={(e) => onFieldChange('allows3DTours', e.target.checked)} className="accent-brand-600 w-4 h-4" />
        {t('admin.subs.tours3D', 'Tours 3D')}
      </label>
      <label className="flex items-center gap-2 text-xs font-bold text-slate-700 cursor-pointer">
        <input type="checkbox" checked={form.allowsVideo} onChange={(e) => onFieldChange('allowsVideo', e.target.checked)} className="accent-brand-600 w-4 h-4" />
        {t('admin.subs.video', 'Videos')}
      </label>
      <label className="flex items-center gap-2 text-xs font-bold text-slate-700 cursor-pointer">
        <input type="checkbox" checked={form.isActive} onChange={(e) => onFieldChange('isActive', e.target.checked)} className="accent-brand-600 w-4 h-4" />
        {t('admin.subs.planActive', 'Plan activo (visible para agentes)')}
      </label>
      <div className="ml-auto flex items-center gap-2">
        <button onClick={onClose} className="px-4 py-2 text-xs font-bold text-slate-500 hover:text-slate-700 hover:bg-slate-100 rounded-xl transition-colors">
          {t('admin.subs.cancel', 'Cancelar')}
        </button>
        <button onClick={onSave} disabled={isSaving} className="inline-flex items-center gap-2 px-5 py-2 bg-emerald-600 hover:bg-emerald-700 disabled:opacity-50 text-white font-extrabold text-xs rounded-xl shadow-md transition-all">
          <Save className="w-4 h-4" />
          {editingPlan ? t('admin.subs.saveChanges', 'Guardar Cambios') : t('admin.subs.createPlan', 'Crear Plan')}
        </button>
      </div>
    </div>
  </div>
);
