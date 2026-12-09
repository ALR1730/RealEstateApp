import React from 'react';
import { Wallet, CheckCircle2, XCircle, MinusCircle, Home, Clock, Percent, TrendingUp } from 'lucide-react';
import type { BuyAbilityResult } from '../../../types';
import { formatCurrencyRD } from '../../../utils/formatters';

const resultStyles: Record<string, { label: string; className: string; Icon: React.ElementType }> = {
  'Aprobado': { label: 'Aprobado', className: 'bg-emerald-50 text-emerald-700 border-emerald-200 dark:bg-emerald-950/40 dark:text-emerald-300 dark:border-emerald-800', Icon: CheckCircle2 },
  'Pre-Aprobado': { label: 'Pre-Aprobado', className: 'bg-amber-50 text-amber-700 border-amber-200 dark:bg-amber-950/40 dark:text-amber-300 dark:border-amber-800', Icon: MinusCircle },
  'No Aprobado': { label: 'No Aprobado', className: 'bg-rose-50 text-rose-700 border-rose-200 dark:bg-rose-950/40 dark:text-rose-300 dark:border-rose-800', Icon: XCircle },
};

interface BuyAbilityResultPanelProps {
  result: BuyAbilityResult | null;
}

export const BuyAbilityResultPanel: React.FC<BuyAbilityResultPanelProps> = ({ result }) => {
  const cfg = result ? resultStyles[result.evaluationResult] || resultStyles['No Aprobado'] : null;

  if (!result || !cfg) {
    return (
      <div className="bg-white dark:bg-slate-900 rounded-3xl p-8 sm:p-10 border border-slate-200 dark:border-slate-800 shadow-xs text-center space-y-3">
        <Wallet className="w-10 h-10 text-brand-300 mx-auto" />
        <p className="text-sm font-bold text-slate-700 dark:text-slate-200">Aún no has evaluado tu capacidad</p>
        <p className="text-xs text-slate-500 dark:text-slate-400">
          Completa el formulario con tu perfil financiero y presiona «Evaluar Capacidad de Compra» para ver tu rango de vivienda recomendado.
        </p>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      <div className={`rounded-3xl p-6 sm:p-8 border shadow-lg text-center space-y-2 break-words ${cfg.className}`}>
        <cfg.Icon className="w-12 h-12 mx-auto" />
        <h2 className="text-2xl font-extrabold uppercase tracking-wide">{cfg.label}</h2>
        <p className="text-xl sm:text-2xl font-extrabold font-mono">{formatCurrencyRD(result.maxPropertyPrice)}</p>
        <p className="text-[11px] font-bold opacity-90">Precio máximo de propiedad que puedes financiar</p>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
        <div className="bg-white dark:bg-slate-900 p-5 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xs flex items-center gap-4 min-w-0">
          <div className="w-12 h-12 rounded-2xl bg-emerald-50 dark:bg-emerald-950/50 text-emerald-600 dark:text-emerald-400 flex items-center justify-center flex-shrink-0">
            <Home className="w-6 h-6" />
          </div>
          <div className="min-w-0 flex-1 overflow-hidden">
            <p className="text-[11px] font-extrabold uppercase tracking-wider text-slate-400 dark:text-slate-500 truncate">Máx. Hipoteca</p>
            <p className="text-base sm:text-lg font-extrabold font-mono text-slate-900 dark:text-white truncate">{formatCurrencyRD(result.maxMortgageAmount)}</p>
          </div>
        </div>

        <div className="bg-white dark:bg-slate-900 p-5 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xs flex items-center gap-4 min-w-0">
          <div className="w-12 h-12 rounded-2xl bg-indigo-50 dark:bg-indigo-950/50 text-indigo-600 dark:text-indigo-400 flex items-center justify-center flex-shrink-0">
            <Clock className="w-6 h-6" />
          </div>
          <div className="min-w-0 flex-1 overflow-hidden">
            <p className="text-[11px] font-extrabold uppercase tracking-wider text-slate-400 dark:text-slate-500 truncate">Cuota Mensual Máx.</p>
            <p className="text-base sm:text-lg font-extrabold font-mono text-slate-900 dark:text-white truncate">{formatCurrencyRD(result.maxMonthlyPayment)}</p>
          </div>
        </div>

        <div className="bg-white dark:bg-slate-900 p-5 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xs flex items-center gap-4 min-w-0">
          <div className="w-12 h-12 rounded-2xl bg-amber-50 dark:bg-amber-950/50 text-amber-600 dark:text-amber-400 flex items-center justify-center flex-shrink-0">
            <Percent className="w-6 h-6" />
          </div>
          <div className="min-w-0 flex-1 overflow-hidden">
            <p className="text-[11px] font-extrabold uppercase tracking-wider text-slate-400 dark:text-slate-500 truncate">Deuda / Ingreso</p>
            <p className="text-base sm:text-lg font-extrabold font-mono text-slate-900 dark:text-white truncate">
              {Number.isFinite(result.debtToIncomeRatio) ? result.debtToIncomeRatio.toFixed(1) : '0.0'}%
            </p>
          </div>
        </div>

        <div className="bg-white dark:bg-slate-900 p-5 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xs flex items-center gap-4 min-w-0">
          <div className="w-12 h-12 rounded-2xl bg-brand-50 dark:bg-slate-800 text-brand-600 dark:text-brand-400 flex items-center justify-center flex-shrink-0 border border-transparent dark:border-slate-700">
            <TrendingUp className="w-6 h-6" />
          </div>
          <div className="min-w-0 flex-1 overflow-hidden">
            <p className="text-[11px] font-extrabold uppercase tracking-wider text-slate-400 dark:text-slate-500 truncate">Tasa Anual / Plazo</p>
            <p className="text-base sm:text-lg font-extrabold text-slate-900 dark:text-white truncate">
              {Number.isFinite(result.estimatedAnnualRate) ? result.estimatedAnnualRate.toFixed(1) : '0.0'}% · {result.recommendedTermYears || 0} años
            </p>
          </div>
        </div>
      </div>

      {result.observations && (
        <div className="bg-sky-50 dark:bg-sky-950/40 border border-sky-200 dark:border-sky-800/60 rounded-2xl p-4 text-xs font-semibold text-sky-900 dark:text-sky-200 leading-relaxed break-words">
          {result.observations}
        </div>
      )}
    </div>
  );
};
