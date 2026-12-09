import React, { useState, useEffect, useRef } from 'react';
import { BuyAbilityResult, BuyAbilityRequest } from '../../types';
import { buyAbilityService } from '../../api/services';
import { Loader } from '../../components/common/Loader';
import { Wallet, Calculator } from 'lucide-react';
import { logger } from '../../utils/logger';
import { BuyAbilityForm } from '../../components/client/buyAbility/BuyAbilityForm';
import { BuyAbilityResultPanel } from '../../components/client/buyAbility/BuyAbilityResultPanel';

const MAX_NUMERIC_AMOUNT = 999_999_999;

function formatThousands(val: number | string): string {
  if (val === '' || val === null || val === undefined) return '';
  const numStr = String(val).replace(/\D/g, '');
  if (!numStr) return '';
  return numStr.replace(/\B(?=(\d{3})+(?!\d))/g, ',');
}

export const BuyAbilityPage: React.FC = () => {
  const [form, setForm] = useState<BuyAbilityRequest>({
    monthlyGrossIncome: 0, monthlyNetIncome: 0, monthlyDebtPayments: 0, availableDownPayment: 0, currency: 'DOP',
  });
  const [rawInputs, setRawInputs] = useState<Record<string, string>>({
    monthlyGrossIncome: '', monthlyNetIncome: '', monthlyDebtPayments: '', availableDownPayment: '',
  });
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [result, setResult] = useState<BuyAbilityResult | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [isEvaluating, setIsEvaluating] = useState<boolean>(false);
  const [isSlowResponse, setIsSlowResponse] = useState<boolean>(false);
  const [error, setError] = useState<string>('');
  const slowTimerRef = useRef<NodeJS.Timeout | null>(null);

  useEffect(() => {
    const load = async () => {
      try {
        const last = await buyAbilityService.getLast();
        if (last) {
          setResult(last);
          setForm({
            monthlyGrossIncome: last.monthlyGrossIncome || 0,
            monthlyNetIncome: last.monthlyNetIncome || 0,
            monthlyDebtPayments: last.monthlyDebtPayments || 0,
            availableDownPayment: last.availableDownPayment || 0,
            currency: last.currency || 'DOP',
          });
          setRawInputs({
            monthlyGrossIncome: last.monthlyGrossIncome ? formatThousands(last.monthlyGrossIncome) : '',
            monthlyNetIncome: last.monthlyNetIncome ? formatThousands(last.monthlyNetIncome) : '',
            monthlyDebtPayments: last.monthlyDebtPayments ? formatThousands(last.monthlyDebtPayments) : '',
            availableDownPayment: last.availableDownPayment ? formatThousands(last.availableDownPayment) : '',
          });
        }
      } catch {
        // ignore
      } finally {
        setIsLoading(false);
      }
    };
    Promise.resolve().then(() => load()).catch(logger.error);
    return () => { if (slowTimerRef.current) clearTimeout(slowTimerRef.current); };
  }, []);

  const handleInputChange = (field: keyof BuyAbilityRequest) => (e: React.ChangeEvent<HTMLInputElement>) => {
    const cleanDigits = e.target.value.replace(/\D/g, '').slice(0, 10);
    const formatted = cleanDigits ? cleanDigits.replace(/\B(?=(\d{3})+(?!\d))/g, ',') : '';
    const numericVal = cleanDigits ? Math.min(Number(cleanDigits), MAX_NUMERIC_AMOUNT) : 0;

    const newForm = { ...form, [field]: numericVal };
    setRawInputs({ ...rawInputs, [field]: formatted });
    setForm(newForm);

    setFieldErrors((prev) => {
      const updated = { ...prev };
      delete updated[field];
      if (field === 'monthlyGrossIncome' || field === 'monthlyNetIncome') {
        const gross = field === 'monthlyGrossIncome' ? numericVal : newForm.monthlyGrossIncome;
        const net = field === 'monthlyNetIncome' ? numericVal : newForm.monthlyNetIncome;
        if (gross > 0 && net > 0 && net > gross) {
          updated.monthlyNetIncome = 'El ingreso neto mensual no puede ser mayor al ingreso bruto mensual.';
        } else if (updated.monthlyNetIncome === 'El ingreso neto mensual no puede ser mayor al ingreso bruto mensual.') {
          delete updated.monthlyNetIncome;
        }
      }
      return updated;
    });
    if (error) setError('');
  };

  const handleBlur = (field: keyof BuyAbilityRequest) => () => {
    const numericVal = form[field] as number;
    const errors: Record<string, string> = { ...fieldErrors };
    if (field === 'monthlyGrossIncome') {
      if (numericVal <= 0) errors.monthlyGrossIncome = 'El ingreso bruto mensual es requerido y debe ser mayor a 0.';
      else delete errors.monthlyGrossIncome;
    }
    if (field === 'monthlyNetIncome') {
      if (numericVal <= 0) errors.monthlyNetIncome = 'El ingreso neto mensual es requerido y debe ser mayor a 0.';
      else if (form.monthlyGrossIncome > 0 && numericVal > form.monthlyGrossIncome) errors.monthlyNetIncome = 'El ingreso neto mensual no puede ser mayor al ingreso bruto mensual.';
      else delete errors.monthlyNetIncome;
    }
    setFieldErrors(errors);
  };

  const validateAll = (): boolean => {
    const errors: Record<string, string> = {};
    if (form.monthlyGrossIncome <= 0) errors.monthlyGrossIncome = 'El ingreso bruto mensual es requerido y debe ser mayor a 0.';
    if (form.monthlyNetIncome <= 0) errors.monthlyNetIncome = 'El ingreso neto mensual es requerido y debe ser mayor a 0.';
    else if (form.monthlyGrossIncome > 0 && form.monthlyNetIncome > form.monthlyGrossIncome) errors.monthlyNetIncome = 'El ingreso neto mensual no puede ser mayor al ingreso bruto mensual.';
    if (form.monthlyDebtPayments < 0) errors.monthlyDebtPayments = 'El total de deudas mensuales no puede ser negativo.';
    if (form.availableDownPayment < 0) errors.availableDownPayment = 'El pago inicial disponible no puede ser negativo.';
    setFieldErrors(errors);
    return Object.keys(errors).length === 0;
  };

  const handleEvaluate = async () => {
    if (!validateAll()) {
      setError('Por favor revisa los campos señalados con error antes de continuar.');
      return;
    }
    setIsEvaluating(true);
    setIsSlowResponse(false);
    setError('');
    slowTimerRef.current = setTimeout(() => setIsSlowResponse(true), 3500);
    try {
      const res = await buyAbilityService.evaluate(form);
      setResult(res);
      setFieldErrors({});
    } catch (err: unknown) {
      const message = err && typeof err === 'object' && 'response' in err
        ? (err as { response?: { data?: { error?: string } } }).response?.data?.error
        : undefined;
      setError(message || 'No se pudo evaluar tu capacidad de compra. Verifica tu conexión e inténtalo nuevamente.');
    } finally {
      if (slowTimerRef.current) clearTimeout(slowTimerRef.current);
      setIsEvaluating(false);
      setIsSlowResponse(false);
    }
  };

  if (isLoading) return <Loader text="Cargando tu perfil financiero..." size="lg" />;

  return (
    <div className="space-y-8 max-w-7xl mx-auto">
      <div className="rounded-3xl bg-gradient-to-r from-navy-950 to-slate-900 p-6 sm:p-8 text-white flex flex-wrap items-center justify-between gap-4 shadow-lg">
        <div className="space-y-1">
          <span className="text-[11px] font-extrabold uppercase tracking-widest text-brand-400 flex items-center gap-1.5">
            <Wallet className="w-4 h-4" /> Capacidad Financiera
          </span>
          <h1 className="text-xl sm:text-2xl font-extrabold">Mi Capacidad de Compra</h1>
          <p className="text-xs text-slate-300 max-w-xl">
            Calcula cuánto financiamiento hipotecario puedes obtener y el rango de propiedades a tu alcance según tu perfil de ingresos y deudas.
          </p>
        </div>
        <div className="text-4xl hidden sm:block">
          <Calculator className="text-brand-400 w-12 h-12 sm:w-14 sm:h-14" />
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6 lg:gap-8 items-start">
        <BuyAbilityForm
          rawInputs={rawInputs}
          fieldErrors={fieldErrors}
          isEvaluating={isEvaluating}
          isSlowResponse={isSlowResponse}
          error={error}
          onInputChange={handleInputChange}
          onBlur={handleBlur}
          onEvaluate={handleEvaluate}
        />
        <BuyAbilityResultPanel result={result} />
      </div>
    </div>
  );
};
