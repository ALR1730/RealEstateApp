import React from 'react';
import { Landmark, Calculator, Loader2, AlertCircle, RefreshCw } from 'lucide-react';
import type { BuyAbilityRequest } from '../../../types';

interface BuyAbilityFormProps {
  rawInputs: Record<string, string>;
  fieldErrors: Record<string, string>;
  isEvaluating: boolean;
  isSlowResponse: boolean;
  error: string;
  onInputChange: (field: keyof BuyAbilityRequest) => (e: React.ChangeEvent<HTMLInputElement>) => void;
  onBlur: (field: keyof BuyAbilityRequest) => () => void;
  onEvaluate: () => void;
}

const FIELDS: Array<{ key: keyof BuyAbilityRequest; label: string; required?: boolean; placeholder: string }> = [
  { key: 'monthlyGrossIncome', label: 'Ingreso Bruto Mensual (RD$)', required: true, placeholder: 'Ej. 65,000' },
  { key: 'monthlyNetIncome', label: 'Ingreso Neto Mensual (RD$)', required: true, placeholder: 'Ej. 50,000' },
  { key: 'monthlyDebtPayments', label: 'Pagos de Deudas Mensuales (RD$)', placeholder: 'Ej. 4,500 (préstamos, tarjetas)' },
  { key: 'availableDownPayment', label: 'Inicial / Separación Disponible (RD$)', placeholder: 'Ej. 300,000 (ahorros disponibles)' },
];

export const BuyAbilityForm: React.FC<BuyAbilityFormProps> = ({
  rawInputs,
  fieldErrors,
  isEvaluating,
  isSlowResponse,
  error,
  onInputChange,
  onBlur,
  onEvaluate,
}) => (
  <div className="bg-white dark:bg-slate-900 rounded-3xl p-6 border border-slate-200 dark:border-slate-800 shadow-xs space-y-5">
    <div className="flex items-center gap-2">
      <Landmark className="w-5 h-5 text-brand-600 dark:text-brand-400" />
      <h2 className="font-extrabold text-slate-900 dark:text-white">Perfil Financiero</h2>
    </div>

    {FIELDS.map(({ key, label, required, placeholder }) => {
      const errMsg = fieldErrors[key];
      return (
        <div key={key} className="space-y-1.5">
          <label className="text-[11px] font-extrabold uppercase tracking-wider text-slate-500 dark:text-slate-400">
            {label} {required && <span className="text-rose-500">*</span>}
          </label>
          <div className="relative">
            <input
              type="text"
              inputMode="numeric"
              value={rawInputs[key] ?? ''}
              onChange={onInputChange(key)}
              onBlur={onBlur(key)}
              className={`w-full px-3.5 py-2.5 rounded-xl border text-sm font-semibold focus:outline-hidden focus:ring-2 dark:bg-slate-800 dark:text-white transition-colors ${
                errMsg ? 'border-rose-400 focus:ring-rose-400 bg-rose-50/20' : 'border-slate-300 dark:border-slate-700 focus:ring-brand-500'
              }`}
              placeholder={placeholder}
            />
          </div>
          {errMsg && (
            <p className="text-xs font-semibold text-rose-600 dark:text-rose-400 flex items-center gap-1">
              <AlertCircle className="w-3.5 h-3.5 flex-shrink-0" />
              {errMsg}
            </p>
          )}
        </div>
      );
    })}

    {isSlowResponse && (
      <div className="p-3.5 bg-amber-50 dark:bg-amber-950/40 border border-amber-200 dark:border-amber-800 rounded-xl text-xs font-semibold text-amber-800 dark:text-amber-200 flex items-center gap-2 animate-pulse">
        <Loader2 className="w-4 h-4 animate-spin flex-shrink-0" />
        <span>Conectando con el servidor... Las instancias en reposo pueden tardar unos segundos en iniciar.</span>
      </div>
    )}

    {error && (
      <div className="p-3.5 bg-rose-50 dark:bg-rose-950/40 border border-rose-200 dark:border-rose-800 rounded-xl text-xs font-semibold text-rose-700 dark:text-rose-300 flex items-center justify-between gap-3">
        <div className="flex items-center gap-2">
          <AlertCircle className="w-4 h-4 flex-shrink-0" />
          <span>{error}</span>
        </div>
        <button
          type="button"
          onClick={onEvaluate}
          disabled={isEvaluating}
          className="px-2.5 py-1 bg-rose-600 hover:bg-rose-700 text-white rounded-lg text-[11px] font-bold inline-flex items-center gap-1 flex-shrink-0 transition-colors"
        >
          <RefreshCw className="w-3 h-3" /> Reintentar
        </button>
      </div>
    )}

    <button
      type="button"
      onClick={onEvaluate}
      disabled={isEvaluating}
      className="w-full py-3 bg-brand-600 hover:bg-brand-700 disabled:opacity-50 disabled:cursor-not-allowed text-white font-extrabold text-xs rounded-2xl shadow-lg shadow-brand-600/30 flex items-center justify-center gap-2 transition-all cursor-pointer"
    >
      {isEvaluating ? (
        <>
          <Loader2 className="w-4 h-4 animate-spin" />
          <span>Evaluando capacidad...</span>
        </>
      ) : (
        <>
          <Calculator className="w-4 h-4" />
          <span>Evaluar Capacidad de Compra</span>
        </>
      )}
    </button>
  </div>
);
