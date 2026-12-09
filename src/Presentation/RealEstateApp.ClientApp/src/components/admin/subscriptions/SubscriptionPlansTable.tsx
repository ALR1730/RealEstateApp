import React from 'react';
import {
  Save,
  Pencil,
  Trash2,
  Power,
  CheckCircle2,
  XCircle,
  Percent,
  Home,
  Star,
  Video,
  Box,
  RefreshCw,
} from 'lucide-react';
import type { SubscriptionPlan } from '../../../types';
import { formatCurrencyRD } from '../../../utils/formatters';

interface SubscriptionPlansTableProps {
  plans: SubscriptionPlan[];
  isLoading: boolean;
  isSaving: boolean;
  editingPlanId: string | null;
  editingValue: string;
  t: (key: string, fallback?: string) => string;
  getPlanDisplayName: (plan: SubscriptionPlan) => string;
  getPlanDisplayDesc: (plan: SubscriptionPlan) => string;
  onEditingValueChange: (val: string) => void;
  onStartEditCommission: (plan: SubscriptionPlan) => void;
  onSaveCommission: (planId: string) => void;
  onOpenEdit: (plan: SubscriptionPlan) => void;
  onToggleActive: (plan: SubscriptionPlan) => void;
  onDeletePlan: (plan: SubscriptionPlan) => void;
}

export const SubscriptionPlansTable: React.FC<SubscriptionPlansTableProps> = ({
  plans,
  isLoading,
  isSaving,
  editingPlanId,
  editingValue,
  t,
  getPlanDisplayName,
  getPlanDisplayDesc,
  onEditingValueChange,
  onStartEditCommission,
  onSaveCommission,
  onOpenEdit,
  onToggleActive,
  onDeletePlan,
}) => (
  <div className="bg-white dark:bg-slate-900 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xs overflow-hidden">
    <div className="overflow-x-auto">
      <table className="w-full text-left text-xs">
        <thead className="bg-slate-50 dark:bg-slate-800/70 border-b border-slate-200 dark:border-slate-800 text-slate-500 dark:text-slate-400 font-extrabold uppercase tracking-wider">
          <tr>
            <th className="px-6 py-4">{t('admin.subs.colName', 'Nombre del Plan')}</th>
            <th className="px-6 py-4">{t('admin.subs.colDesc', 'Descripción')}</th>
            <th className="px-6 py-4">{t('admin.subs.colPrice', 'Precio Mensual')}</th>
            <th className="px-6 py-4">{t('admin.subs.colLimits', 'Límites')}</th>
            <th className="px-6 py-4">{t('admin.subs.colCommission', 'Comisión por Venta')}</th>
            <th className="px-6 py-4">{t('admin.subs.colBenefits', 'Beneficios')}</th>
            <th className="px-6 py-4">{t('admin.subs.colStatus', 'Estado')}</th>
            <th className="px-6 py-4 text-right">{t('admin.subs.colActions', 'Acciones')}</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
          {plans.map((plan) => (
            <tr key={plan.id} className={`hover:bg-slate-50/50 dark:hover:bg-slate-800/40 ${!plan.isActive ? 'opacity-60' : ''}`}>
              <td className="px-6 py-4 font-bold text-slate-900 dark:text-white text-sm">{getPlanDisplayName(plan)}</td>
              <td className="px-6 py-4 text-slate-500 dark:text-slate-400 max-w-xs">{getPlanDisplayDesc(plan)}</td>
              <td className="px-6 py-4 font-mono font-bold text-slate-900 dark:text-white text-sm">
                {plan.monthlyPrice === 0 ? t('admin.subs.free', 'Gratuito') : formatCurrencyRD(plan.monthlyPrice)}
              </td>
              <td className="px-6 py-4 space-y-1">
                <span className="flex items-center gap-1 font-bold text-slate-700 dark:text-slate-300">
                  <Home className="w-3 h-3 text-brand-600 dark:text-brand-400" />
                  {t('admin.subs.upToActive', 'Hasta {0} activas').replace('{0}', String(plan.maxActiveProperties ?? 3))}
                </span>
                <span className="flex items-center gap-1 font-bold text-amber-600 dark:text-amber-400">
                  <Star className="w-3 h-3" />
                  {t('admin.subs.featuredCount', '{0} destacadas').replace('{0}', String(plan.maxFeaturedProperties))}
                </span>
              </td>
              <td className="px-6 py-4">
                {editingPlanId === plan.id ? (
                  <div className="flex items-center gap-1.5">
                    <input
                      type="number"
                      min={0}
                      max={100}
                      step={0.25}
                      value={editingValue}
                      onChange={(e) => onEditingValueChange(e.target.value)}
                      className="w-20 rounded-lg border border-brand-300 bg-slate-50 px-2 py-1.5 text-xs font-mono font-bold text-slate-800 focus:outline-none focus:ring-1 focus:ring-brand-500"
                      autoFocus
                    />
                    <span className="text-xs font-bold text-slate-400">%</span>
                    <button
                      onClick={() => onSaveCommission(plan.id)}
                      disabled={isSaving}
                      className="p-1.5 bg-emerald-600 hover:bg-emerald-700 disabled:opacity-50 text-white rounded-lg transition-colors"
                      title={t('admin.subs.saveCommission', 'Guardar comisión')}
                    >
                      <Save className="w-3.5 h-3.5" />
                    </button>
                  </div>
                ) : (
                  <button
                    onClick={() => onStartEditCommission(plan)}
                    className="inline-flex items-center gap-1 font-mono font-extrabold text-brand-700 bg-brand-50 border border-brand-100 px-2.5 py-1 rounded-lg hover:ring-1 hover:ring-brand-400 transition-all"
                    title={t('admin.subs.editCommission', 'Editar comisión')}
                  >
                    <Percent className="w-3 h-3" />
                    {(plan.commissionPercentage ?? 5.0).toFixed(2)}%
                  </button>
                )}
                <p className="text-[10px] text-slate-400 mt-1">
                  {t('admin.subs.appliesToNew', 'Se aplica a cierres nuevos según el plan del agente.')}
                </p>
              </td>
              <td className="px-6 py-4 space-y-1">
                <span className="inline-flex items-center gap-1 text-[11px] font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded-md">
                  <CheckCircle2 className="w-3 h-3" /> {t('admin.subs.kycBenefit', 'Verificación KYC')}
                </span>
                {plan.allows3DTours && (
                  <span className="inline-flex items-center gap-1 text-[11px] font-bold text-brand-700 bg-brand-50 px-2 py-0.5 rounded-md">
                    <Box className="w-3 h-3" /> {t('admin.subs.tours3D', 'Tours 3D')}
                  </span>
                )}
                {plan.allowsVideo && (
                  <span className="inline-flex items-center gap-1 text-[11px] font-bold text-royal-700 bg-indigo-50 px-2 py-0.5 rounded-md">
                    <Video className="w-3 h-3" /> {t('admin.subs.video', 'Videos')}
                  </span>
                )}
              </td>
              <td className="px-6 py-4">
                {plan.isActive ? (
                  <span className="inline-flex items-center gap-1 text-[11px] font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded-md">
                    <CheckCircle2 className="w-3 h-3" /> {t('admin.subs.active', 'Activo')}
                  </span>
                ) : (
                  <span className="inline-flex items-center gap-1 text-[11px] font-bold text-slate-500 bg-slate-100 px-2 py-0.5 rounded-md">
                    <XCircle className="w-3 h-3" /> {t('admin.subs.inactive', 'Inactivo')}
                  </span>
                )}
              </td>
              <td className="px-6 py-4">
                <div className="flex items-center justify-end gap-1">
                  <button onClick={() => onOpenEdit(plan)} className="p-2 text-slate-400 hover:text-brand-600 hover:bg-brand-50 rounded-lg transition-colors" title={t('admin.subs.editPlan', 'Editar plan')}>
                    <Pencil className="w-4 h-4" />
                  </button>
                  <button
                    onClick={() => onToggleActive(plan)}
                    disabled={isSaving}
                    className={`p-2 rounded-lg transition-colors disabled:opacity-50 ${plan.isActive ? 'text-slate-400 hover:text-amber-600 hover:bg-amber-50' : 'text-emerald-600 hover:bg-emerald-50'}`}
                    title={plan.isActive ? t('admin.subs.deactivatePlan', 'Desactivar plan') : t('admin.subs.activatePlan', 'Activar plan')}
                  >
                    <Power className="w-4 h-4" />
                  </button>
                  <button onClick={() => onDeletePlan(plan)} disabled={isSaving} className="p-2 text-slate-400 hover:text-rose-600 hover:bg-rose-50 rounded-lg transition-colors disabled:opacity-50" title={t('admin.subs.deletePlan', 'Eliminar plan')}>
                    <Trash2 className="w-4 h-4" />
                  </button>
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>

      {plans.length === 0 && !isLoading && (
        <div className="flex flex-col items-center gap-3 py-14 text-center">
          <RefreshCw className="w-8 h-8 text-slate-300" />
          <p className="text-xs text-slate-400">
            {t('admin.subs.empty', 'No hay planes de suscripción registrados. Crea el primero con el botón "Nuevo Plan".')}
          </p>
        </div>
      )}
    </div>
  </div>
);
