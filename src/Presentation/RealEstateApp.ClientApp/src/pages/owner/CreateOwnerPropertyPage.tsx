import React, { useState, useCallback } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { ownersService } from '../../api/services';
import { Loader } from '../../components/common/Loader';
import { ArrowLeft, AlertCircle } from 'lucide-react';
import { logger } from '../../utils/logger';
import { PropertyPhotoUploadSection } from '../../components/properties/form/PropertyPhotoUploadSection';
import { PropertyCoreFieldsSection } from '../../components/properties/form/PropertyCoreFieldsSection';
import { PropertyAmenitiesSection } from '../../components/properties/form/PropertyAmenitiesSection';
import { buildPropertyFormData, usePropertyForm } from '../../components/properties/form/usePropertyForm';

export const CreateOwnerPropertyPage: React.FC = () => {
  const { id } = useParams<{ id?: string }>();
  const navigate = useNavigate();
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const loadPropertyById = useCallback((propId: string) => ownersService.getProperty(propId), []);
  const {
    isEditing, propertyTypes, saleTypes, improvements, provinces, municipalities,
    selectedImprovements, files, previews, isLoading, form, setForm,
    handleProvinceChange, handleFileSelect, handleRemoveFile, handleToggleImprovement,
  } = usePropertyForm({
    id,
    maxPhotos: 10,
    defaultSector: '',
    loadPropertyById,
  });

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!form.name.trim() || !form.propertyTypeId || !form.saleTypeId || !form.price || !form.provinceId || !form.municipalityId || !form.fullAddress.trim() || !form.montoSeparacion || !form.porcentajeInicialRequerido) {
      setError('Por favor completa los campos requeridos.');
      return;
    }

    try {
      setIsSubmitting(true);
      setError(null);
      const formData = buildPropertyFormData(form, selectedImprovements, files, {
        editPublicId: isEditing && id ? id : undefined,
      });
      if (isEditing && id) {
        await ownersService.updateProperty(id, formData);
      } else {
        await ownersService.createProperty(formData);
      }
      navigate('/owner');
    } catch (err: unknown) {
      logger.error('Error saving owner property:', err);
      const apiError = (err as { response?: { data?: { error?: string } } })?.response?.data?.error;
      setError(apiError || 'Error al publicar la propiedad directa.');
    } finally {
      setIsSubmitting(false);
    }
  };

  if (isLoading) return <Loader text="Cargando formulario..." />;

  return (
    <div className="max-w-4xl mx-auto space-y-8 pb-20">
      <div className="flex items-center justify-between pb-4 border-b border-slate-200">
        <div>
          <button type="button" onClick={() => navigate('/owner')} className="flex items-center gap-1 text-xs font-bold text-slate-500 hover:text-slate-900 mb-2">
            <ArrowLeft className="w-3.5 h-3.5" />
            <span>Volver a Mis Inmuebles</span>
          </button>
          <h2 className="text-2xl font-extrabold text-slate-900 tracking-tight">
            {isEditing ? 'Editar Inmueble Directo' : 'Publicar Inmueble Directo (Propietario)'}
          </h2>
          <p className="text-xs text-slate-500 mt-0.5">
            {isEditing
              ? 'Actualiza los datos e imágenes de tu listado directo sin comisiones.'
              : 'Ingresa los datos y sube hasta 10 fotos para tu listado directo sin comisiones.'}
          </p>
        </div>
      </div>

      <form onSubmit={handleSubmit} className="space-y-6">
        <PropertyPhotoUploadSection
          previews={previews}
          maxPhotos={10}
          title="Fotografías del Inmueble (Hasta 10)"
          countLabel={`${previews.length} / 10 Fotos`}
          addLabel="Subir Fotos"
          accent="amber"
          onFileSelect={handleFileSelect}
          onRemoveFile={handleRemoveFile}
        />

        <PropertyCoreFieldsSection
          form={form}
          propertyTypes={propertyTypes}
          saleTypes={saleTypes}
          provinces={provinces}
          municipalities={municipalities}
          descriptionRows={3}
          onUpdateField={(field, val) => setForm((prev) => ({ ...prev, [field]: val }))}
          onProvinceChange={handleProvinceChange}
          labels={{
            sectionTitle: 'Datos Principales',
            propName: 'Nombre o Título del Inmueble *',
            propNamePlaceholder: 'Ej: Casa en venta en Ensanche La Fe',
            propType: 'Tipo de Propiedad *',
            selectPropType: 'Selecciona tipo...',
            saleType: 'Modalidad de Venta *',
            selectSaleType: 'Selecciona modalidad...',
            price: 'Precio (RD$) *',
            bedrooms: 'Habitaciones',
            bathrooms: 'Baños',
            sqm: 'Metros²',
            separationAmount: 'Monto de Separación (RD$) *',
            downPaymentPercent: 'Porcentaje Inicial (%) *',
            province: 'Provincia *',
            selectProvince: 'Seleccione la provincia...',
            municipality: 'Municipio *',
            selectMunicipality: 'Seleccione el municipio...',
            selectProvinceFirst: 'Primero seleccione la provincia',
            sector: 'Sector / Barrio *',
            sectorPlaceholder: 'Ej: Ensanche La Fe',
            fullAddress: 'Dirección Completa *',
            fullAddressPlaceholder: 'Ej: Calle Principal No. 12, Ensanche La Fe',
            description: 'Descripción',
          }}
        />

        <PropertyAmenitiesSection
          title="Amenidades y Mejoras Incluidas"
          improvements={improvements}
          selectedIds={selectedImprovements}
          accent="amber"
          onToggle={handleToggleImprovement}
        />

        {error && (
          <div className="p-4 bg-rose-50 rounded-2xl border border-rose-200 text-xs text-rose-700 flex items-center gap-2 font-semibold">
            <AlertCircle className="w-5 h-5 shrink-0 text-rose-600" />
            <span>{error}</span>
          </div>
        )}

        <div className="flex justify-end gap-2 pt-2">
          <button type="button" onClick={() => navigate('/owner')} className="px-6 py-2.5 rounded-xl border border-slate-200 font-bold text-xs text-slate-600 hover:bg-slate-100">
            Cancelar
          </button>
          <button type="submit" disabled={isSubmitting} className="px-6 py-2.5 bg-amber-500 hover:bg-amber-600 text-navy-950 font-extrabold text-xs rounded-xl shadow-md">
            {isSubmitting ? 'Guardando...' : isEditing ? 'Guardar Cambios' : 'Publicar Inmueble Directo'}
          </button>
        </div>
      </form>
    </div>
  );
};
