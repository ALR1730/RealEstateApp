import React, { useState, useEffect } from 'react';
import { subscriptionsService } from '../../api/services';
import { SubscriptionPlan, SubscriptionPlanInput } from '../../types';
import { getApiErrorMessage } from '../../utils/formatters';
import { Loader } from '../../components/common/Loader';
import { Award, PlusCircle } from 'lucide-react';
import { useLanguage } from '../../context/LanguageContext';
import { logger } from '../../utils/logger';
import { SubscriptionPlanFormModal } from '../../components/admin/subscriptions/SubscriptionPlanFormModal';
import { SubscriptionPlansTable } from '../../components/admin/subscriptions/SubscriptionPlansTable';

const emptyForm: SubscriptionPlanInput = {
  name: '', description: '', monthlyPrice: 0, maxActiveProperties: 3, maxFeaturedProperties: 0,
  allows3DTours: true, allowsVideo: true, commissionPercentage: 5, isActive: true,
};

export const ManageSubscriptionsPage: React.FC = () => {
  const { t } = useLanguage();
  const [plans, setPlans] = useState<SubscriptionPlan[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [editingPlanId, setEditingPlanId] = useState<string | null>(null);
  const [editingValue, setEditingValue] = useState<string>('');
  const [isSaving, setIsSaving] = useState(false);
  const [editorOpen, setEditorOpen] = useState(false);
  const [editingPlan, setEditingPlan] = useState<SubscriptionPlan | null>(null);
  const [form, setForm] = useState<SubscriptionPlanInput>(emptyForm);

  const loadPlans = async () => {
    try {
      setIsLoading(true);
      const data = await subscriptionsService.getAdminPlans();
      setPlans(data || []);
    } catch (err) {
      logger.error('Error loading subscription plans:', err);
    } finally {
      setIsLoading(false);
    }
  };

  useEffect(() => {
    Promise.resolve().then(() => loadPlans()).catch(logger.error);
  }, []);

  const openCreate = () => {
    setEditingPlan(null);
    setForm(emptyForm);
    setEditorOpen(true);
  };

  const openEdit = (plan: SubscriptionPlan) => {
    setEditingPlan(plan);
    setForm({
      name: plan.name,
      description: plan.description || '',
      monthlyPrice: plan.monthlyPrice,
      maxActiveProperties: plan.maxActiveProperties ?? 3,
      maxFeaturedProperties: plan.maxFeaturedProperties,
      allows3DTours: plan.allows3DTours ?? true,
      allowsVideo: plan.allowsVideo ?? true,
      commissionPercentage: plan.commissionPercentage ?? 5,
      isActive: plan.isActive ?? true,
    });
    setEditorOpen(true);
  };

  const savePlan = async () => {
    if (!form.name.trim()) {
      alert(t('admin.subs.nameRequired', 'El nombre del plan es obligatorio.'));
      return;
    }
    if (form.monthlyPrice < 0) {
      alert(t('admin.subs.negativePrice', 'El precio mensual no puede ser negativo.'));
      return;
    }
    try {
      setIsSaving(true);
      if (editingPlan) {
        await subscriptionsService.updatePlan(editingPlan.id, form);
      } else {
        await subscriptionsService.createPlan({ ...form, name: form.name.trim() });
      }
      setEditorOpen(false);
      await loadPlans();
    } catch (err) {
      logger.error('Error saving subscription plan:', err);
      alert(t('admin.subs.errorSaving', 'Error al guardar el plan de suscripción.'));
    } finally {
      setIsSaving(false);
    }
  };

  const getPlanDisplayName = (plan: SubscriptionPlan) => {
    const lower = plan.name.toLowerCase();
    if (lower.includes('gratuito') || lower.includes('starter')) return t('admin.subs.planStarter', plan.name);
    if (lower.includes('profesional') || lower.includes('pro')) return t('admin.subs.planPro', plan.name);
    if (lower.includes('inmobiliaria') || lower.includes('premium') || lower.includes('brokerage')) return t('admin.subs.planAgency', plan.name);
    return plan.name;
  };

  const getPlanDisplayDesc = (plan: SubscriptionPlan) => {
    if (!plan.description) return '';
    const desc = plan.description;
    if (desc.includes('comenzando') || desc.includes('esporádica')) return t('admin.subs.planStarterDesc', desc);
    if (desc.includes('agentes activos') || desc.includes('mayor visibilidad')) return t('admin.subs.planProDesc', desc);
    if (desc.includes('firmas inmobiliarias') || desc.includes('top producers')) return t('admin.subs.planAgencyDesc', desc);
    return desc;
  };

  const toggleActive = async (plan: SubscriptionPlan) => {
    try {
      setIsSaving(true);
      await subscriptionsService.setPlanActive(plan.id, !plan.isActive);
      await loadPlans();
    } catch (err) {
      logger.error('Error toggling plan:', err);
      alert(t('admin.subs.errorToggling', 'Error al cambiar el estado del plan.'));
    } finally {
      setIsSaving(false);
    }
  };

  const deletePlan = async (plan: SubscriptionPlan) => {
    if (!confirm(t('admin.subs.deletePlanConfirm', '¿Eliminar el plan "{0}"? Esta acción no se puede deshacer.').replace('{0}', getPlanDisplayName(plan)))) return;
    try {
      setIsSaving(true);
      await subscriptionsService.deletePlan(plan.id);
      await loadPlans();
    } catch (err: unknown) {
      logger.error('Error deleting plan:', err);
      alert(getApiErrorMessage(err, t('admin.subs.errorDeleting', 'No se pudo eliminar el plan.')));
    } finally {
      setIsSaving(false);
    }
  };

  const saveCommission = async (planId: string) => {
    const value = parseFloat(editingValue);
    if (isNaN(value) || value < 0 || value > 100) {
      alert(t('admin.subs.valCommission', 'Ingresa un porcentaje entre 0 y 100.'));
      return;
    }
    try {
      setIsSaving(true);
      await subscriptionsService.updatePlanCommission(planId, value);
      setEditingPlanId(null);
      await loadPlans();
    } catch (err) {
      logger.error('Error updating commission:', err);
      alert(t('admin.subs.errorUpdatingCommission', 'Error al actualizar el porcentaje de comisión.'));
    } finally {
      setIsSaving(false);
    }
  };

  if (isLoading) return <Loader text={t('admin.subs.loading', 'Cargando planes de suscripción...')} />;

  const activeCount = plans.filter((p) => p.isActive).length;

  return (
    <div className="space-y-8 pb-16">
      <div className="flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4 pb-4 border-b border-slate-200 dark:border-slate-800">
        <div>
          <h2 className="text-2xl font-extrabold text-slate-900 dark:text-white tracking-tight flex items-center gap-2">
            <Award className="w-7 h-7 text-brand-600 dark:text-brand-400" />
            {t('admin.subs.title', 'Membresías y Planes de Agentes')}
          </h2>
          <p className="text-xs text-slate-500 dark:text-slate-400 mt-0.5">
            {t('admin.subs.subtitle', 'Configuración de tarifas, límites de inmuebles destacados y beneficios para corredores asociados.')}
          </p>
        </div>

        <button onClick={openCreate} className="inline-flex items-center gap-2 px-4 py-2.5 bg-brand-600 hover:bg-brand-700 text-white font-extrabold text-xs rounded-xl shadow-md transition-all">
          <PlusCircle className="w-4 h-4" />
          {t('admin.subs.newPlan', 'Nuevo Plan')}
        </button>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-3 gap-6">
        <div className="bg-white dark:bg-slate-900 p-6 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xs space-y-1">
          <span className="text-xs font-bold text-slate-400 dark:text-slate-500 uppercase">{t('admin.subs.activePlans', 'Planes Activos')}</span>
          <p className="text-2xl font-extrabold font-mono text-emerald-600 dark:text-emerald-400">{activeCount} / {plans.length}</p>
        </div>
        <div className="bg-white dark:bg-slate-900 p-6 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xs space-y-1">
          <span className="text-xs font-bold text-slate-400 dark:text-slate-500 uppercase">{t('admin.subs.revenueModel', 'Modelo de Ingresos')}</span>
          <p className="text-2xl font-extrabold font-mono text-emerald-600 dark:text-emerald-400">{t('admin.subs.saasRecurring', 'SaaS Recurrente')}</p>
        </div>
        <div className="bg-white dark:bg-slate-900 p-6 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xs space-y-1">
          <span className="text-xs font-bold text-slate-400 dark:text-slate-500 uppercase">{t('admin.subs.baseCurrency', 'Moneda Base')}</span>
          <p className="text-2xl font-extrabold font-mono text-brand-600 dark:text-brand-400">{t('admin.subs.rdCurrency', 'Pesos Dominicanos (RD$)')}</p>
        </div>
      </div>

      {editorOpen && (
        <SubscriptionPlanFormModal
          editingPlan={editingPlan}
          editingPlanDisplayName={editingPlan ? getPlanDisplayName(editingPlan) : ''}
          form={form}
          isSaving={isSaving}
          t={t}
          onFieldChange={(field, val) => setForm((prev) => ({ ...prev, [field]: val }))}
          onClose={() => setEditorOpen(false)}
          onSave={savePlan}
        />
      )}

      <SubscriptionPlansTable
        plans={plans}
        isLoading={isLoading}
        isSaving={isSaving}
        editingPlanId={editingPlanId}
        editingValue={editingValue}
        t={t}
        getPlanDisplayName={getPlanDisplayName}
        getPlanDisplayDesc={getPlanDisplayDesc}
        onEditingValueChange={setEditingValue}
        onStartEditCommission={(plan) => { setEditingPlanId(plan.id); setEditingValue(plan.commissionPercentage?.toString() ?? '5'); }}
        onSaveCommission={saveCommission}
        onOpenEdit={openEdit}
        onToggleActive={toggleActive}
        onDeletePlan={deletePlan}
      />
    </div>
  );
};
