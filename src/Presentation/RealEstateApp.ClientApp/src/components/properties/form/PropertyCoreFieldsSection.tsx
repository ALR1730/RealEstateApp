import React from 'react';
import { DollarSign } from 'lucide-react';
import type { PropertyType, SaleType } from '../../../types';

export interface PropertyFormValues {
  propertyTypeId: string;
  saleTypeId: string;
  name: string;
  price: string;
  landSizeMeters: string;
  bedrooms: string;
  bathrooms: string;
  description: string;
  provinceId: string;
  municipalityId: string;
  sector: string;
  fullAddress: string;
  montoSeparacion: string;
  porcentajeInicialRequerido: string;
  latitude?: string;
  longitude?: string;
  videoTourUrl?: string;
  virtualTour360Url?: string;
}

export interface PropertyFormLabels {
  sectionTitle: string;
  propName: string;
  propNamePlaceholder: string;
  propType: string;
  selectPropType: string;
  saleType: string;
  selectSaleType: string;
  price: string;
  bedrooms: string;
  bathrooms: string;
  sqm: string;
  separationAmount: string;
  downPaymentPercent: string;
  province: string;
  selectProvince: string;
  municipality: string;
  selectMunicipality: string;
  selectProvinceFirst: string;
  sector: string;
  sectorPlaceholder: string;
  fullAddress: string;
  fullAddressPlaceholder: string;
  description: string;
  descriptionPlaceholder?: string;
}

interface PropertyCoreFieldsSectionProps {
  form: PropertyFormValues;
  labels: PropertyFormLabels;
  propertyTypes: PropertyType[];
  saleTypes: SaleType[];
  provinces: { id: number; name: string }[];
  municipalities: { id: number; name: string }[];
  descriptionRows?: number;
  onUpdateField: <K extends keyof PropertyFormValues>(field: K, value: PropertyFormValues[K]) => void;
  onProvinceChange: (provinceId: string) => void;
}

export const PropertyCoreFieldsSection: React.FC<PropertyCoreFieldsSectionProps> = ({
  form,
  labels,
  propertyTypes,
  saleTypes,
  provinces,
  municipalities,
  descriptionRows = 4,
  onUpdateField,
  onProvinceChange,
}) => {
  const inputCls = 'w-full px-3.5 py-2 text-xs sm:text-sm rounded-xl border border-slate-200 dark:border-slate-700 focus:ring-2 focus:ring-brand-500 bg-white dark:bg-slate-800 text-slate-900 dark:text-white';
  const selectCls = 'w-full px-3.5 py-2.5 text-xs sm:text-sm rounded-xl border border-slate-200 dark:border-slate-700 focus:ring-2 focus:ring-brand-500 bg-white dark:bg-slate-800 text-slate-900 dark:text-white';
  const labelCls = 'block text-xs font-bold text-slate-700 dark:text-slate-300 uppercase tracking-wider mb-1.5';

  return (
    <div className="bg-white dark:bg-slate-900 p-6 sm:p-8 rounded-3xl border border-slate-200 dark:border-slate-800 shadow-xs space-y-6">
      <h3 className="font-bold text-base text-slate-900 dark:text-white">{labels.sectionTitle}</h3>

      <div>
        <label className={labelCls}>{labels.propName}</label>
        <input
          type="text"
          required
          placeholder={labels.propNamePlaceholder}
          value={form.name}
          onChange={(e) => onUpdateField('name', e.target.value)}
          className={inputCls}
        />
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
        <div>
          <label className={labelCls}>{labels.propType}</label>
          <select required value={form.propertyTypeId} onChange={(e) => onUpdateField('propertyTypeId', e.target.value)} className={selectCls}>
            <option value="">{labels.selectPropType}</option>
            {propertyTypes.map((pt) => <option key={pt.id} value={pt.id}>{pt.name}</option>)}
          </select>
        </div>

        <div>
          <label className={labelCls}>{labels.saleType}</label>
          <select required value={form.saleTypeId} onChange={(e) => onUpdateField('saleTypeId', e.target.value)} className={selectCls}>
            <option value="">{labels.selectSaleType}</option>
            {saleTypes.map((st) => <option key={st.id} value={st.id}>{st.name}</option>)}
          </select>
        </div>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <div>
          <label className={labelCls}>{labels.price}</label>
          <div className="relative">
            <DollarSign className="w-4 h-4 absolute left-3 top-3 text-slate-400" />
            <input
              type="number"
              required
              min={1}
              placeholder="Ej: 5500000"
              value={form.price}
              onChange={(e) => onUpdateField('price', e.target.value)}
              className="w-full pl-9 pr-3 py-2 text-xs sm:text-sm font-mono font-bold rounded-xl border border-slate-200 dark:border-slate-700 focus:ring-2 focus:ring-brand-500 bg-slate-50/50 dark:bg-slate-800 text-slate-900 dark:text-white"
            />
          </div>
        </div>
        <div>
          <label className={labelCls}>{labels.bedrooms}</label>
          <input type="number" min={0} placeholder="3" value={form.bedrooms} onChange={(e) => onUpdateField('bedrooms', e.target.value)} className={inputCls} />
        </div>
        <div>
          <label className={labelCls}>{labels.bathrooms}</label>
          <input type="number" min={0} placeholder="2" value={form.bathrooms} onChange={(e) => onUpdateField('bathrooms', e.target.value)} className={inputCls} />
        </div>
        <div>
          <label className={labelCls}>{labels.sqm}</label>
          <input type="number" min={1} placeholder="150" value={form.landSizeMeters} onChange={(e) => onUpdateField('landSizeMeters', e.target.value)} className={inputCls} />
        </div>
        <div>
          <label className={labelCls}>{labels.separationAmount}</label>
          <input type="number" required min={1} placeholder="Ej: 500000" value={form.montoSeparacion} onChange={(e) => onUpdateField('montoSeparacion', e.target.value)} className={inputCls} />
        </div>
        <div>
          <label className={labelCls}>{labels.downPaymentPercent}</label>
          <input type="number" required min={1} max={100} placeholder="Ej: 20" value={form.porcentajeInicialRequerido} onChange={(e) => onUpdateField('porcentajeInicialRequerido', e.target.value)} className={inputCls} />
        </div>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
        <div>
          <label className={labelCls}>{labels.province}</label>
          <select required value={form.provinceId} onChange={(e) => onProvinceChange(e.target.value)} className={selectCls}>
            <option value="">{labels.selectProvince}</option>
            {provinces.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}
          </select>
        </div>
        <div>
          <label className={labelCls}>{labels.municipality}</label>
          <select required disabled={!form.provinceId} value={form.municipalityId} onChange={(e) => onUpdateField('municipalityId', e.target.value)} className={`${selectCls} disabled:opacity-50`}>
            <option value="">{form.provinceId ? labels.selectMunicipality : labels.selectProvinceFirst}</option>
            {municipalities.map((m) => <option key={m.id} value={m.id}>{m.name}</option>)}
          </select>
        </div>
        <div>
          <label className={labelCls}>{labels.sector}</label>
          <input type="text" required placeholder={labels.sectorPlaceholder} value={form.sector} onChange={(e) => onUpdateField('sector', e.target.value)} className={inputCls} />
        </div>
      </div>

      <div>
        <label className={labelCls}>{labels.fullAddress}</label>
        <input type="text" required placeholder={labels.fullAddressPlaceholder} value={form.fullAddress} onChange={(e) => onUpdateField('fullAddress', e.target.value)} className={inputCls} />
      </div>

      <div>
        <label className={labelCls}>{labels.description}</label>
        <textarea rows={descriptionRows} required placeholder={labels.descriptionPlaceholder} value={form.description} onChange={(e) => onUpdateField('description', e.target.value)} className={inputCls} />
      </div>
    </div>
  );
};
