import React, { useState, useCallback } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { propertiesService } from '../../api/services';
import { Loader } from '../../components/common/Loader';
import { useLanguage } from '../../context/LanguageContext';
import { ArrowLeft, AlertCircle } from 'lucide-react';
import { logger } from '../../utils/logger';
import { PropertyPhotoUploadSection } from '../../components/properties/form/PropertyPhotoUploadSection';
import { PropertyCoreFieldsSection } from '../../components/properties/form/PropertyCoreFieldsSection';
import { PropertyAmenitiesSection } from '../../components/properties/form/PropertyAmenitiesSection';
import { PropertyVirtualToursSection } from '../../components/properties/form/PropertyVirtualToursSection';
import { buildPropertyFormData, usePropertyForm } from '../../components/properties/form/usePropertyForm';

export const CreateEditPropertyPage: React.FC = () => {
  const { t } = useLanguage();
  const { id } = useParams<{ id?: string }>();
  const navigate = useNavigate();
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const loadPropertyById = useCallback((propId: string) => propertiesService.getById(propId), []);
  const {
    isEditing, propertyTypes, saleTypes, improvements, provinces, municipalities,
    selectedImprovements, files, previews, isLoading, form, setForm,
    handleProvinceChange, handleFileSelect, handleRemoveFile, handleToggleImprovement,
  } = usePropertyForm({
    id,
    maxPhotos: 15,
    defaultSector: 'Piantini',
    includeCoordinatesAndMedia: true,
    loadPropertyById,
  });

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!form.propertyTypeId || !form.saleTypeId || !form.name.trim() || !form.price || !form.provinceId || !form.municipalityId || !form.fullAddress.trim() || !form.montoSeparacion || !form.porcentajeInicialRequerido) {
      setError(t('agent.propForm.reqFieldsError', 'Por favor completa los campos requeridos.'));
      return;
    }

    try {
      setIsSubmitting(true);
      setError(null);
      const formData = buildPropertyFormData(form, selectedImprovements, files, {
        includeCoordinatesAndMedia: true,
        editPublicId: isEditing && id ? id : undefined,
      });
      if (isEditing && id) {
        await propertiesService.update(id, formData);
      } else {
        await propertiesService.create(formData);
      }
      navigate('/agent/properties');
    } catch (err: unknown) {
      logger.error('Error saving property:', err);
      const apiError = (err as { response?: { data?: { error?: string } } })?.response?.data?.error;
      setError(apiError || t('common.error', 'Error al registrar la propiedad. Revisa los datos ingresados.'));
    } finally {
      setIsSubmitting(false);
    }
  };

  if (isLoading) return <Loader text={t('agent.propForm.loadingCatalogs', 'Cargando formulario y catálogos...')} />;

  return (
    <div className="max-w-4xl mx-auto space-y-8 pb-20">
      <div className="flex items-center justify-between pb-4 border-b border-slate-200 dark:border-slate-800">
        <div>
          <button type="button" onClick={() => navigate(-1)} className="flex items-center gap-1 text-xs font-bold text-slate-500 hover:text-slate-900 dark:hover:text-slate-200 mb-2">
            <ArrowLeft className="w-3.5 h-3.5" />
            <span>{t('agent.propForm.back', 'Volver a Mis Propiedades')}</span>
          </button>
          <h2 className="text-2xl font-extrabold text-slate-900 dark:text-white tracking-tight">
            {isEditing ? t('agent.propForm.editTitle', 'Editar Inmueble Publicado') : t('agent.propForm.createTitle', 'Publicar Nuevo Inmueble en RD$')}
          </h2>
          <p className="text-xs text-slate-500 dark:text-slate-400 mt-0.5">
            {t('agent.propForm.subtitle', 'Carga hasta 15 fotografías, amenidades y enlaces a tours virtuales 360°.')}
          </p>
        </div>
      </div>

      <form onSubmit={handleSubmit} className="space-y-8">
        <PropertyPhotoUploadSection
          previews={previews}
          maxPhotos={15}
          title={t('agent.propForm.galleryTitle', 'Galería Fotográfica (Hasta 15 Fotos)')}
          subtitle={t('agent.propForm.gallerySubtitle', 'La primera imagen seleccionada será la portada principal de la propiedad.')}
          countLabel={`${previews.length} / 15 ${t('agent.propForm.photosCount', 'Fotos')}`}
          addLabel={t('agent.propForm.addPhotos', 'Agregar Fotos')}
          coverBadgeLabel={t('agent.propForm.coverBadge', 'Portada')}
          deleteTitle={t('common.delete', 'Eliminar foto')}
          onFileSelect={handleFileSelect}
          onRemoveFile={handleRemoveFile}
        />

        <PropertyCoreFieldsSection
          form={form}
          propertyTypes={propertyTypes}
          saleTypes={saleTypes}
          provinces={provinces}
          municipalities={municipalities}
          onUpdateField={(field, val) => setForm((prev) => ({ ...prev, [field]: val }))}
          onProvinceChange={handleProvinceChange}
          labels={{
            sectionTitle: t('agent.propForm.mainDetails', 'Datos Principales del Inmueble'),
            propName: t('agent.propForm.propName', 'Nombre o Título del Inmueble *'),
            propNamePlaceholder: t('agent.propForm.propNamePlaceholder', 'Ej: Apartamento de lujo en Bella Vista'),
            propType: t('agent.propForm.propType', 'Tipo de Propiedad *'),
            selectPropType: t('agent.propForm.selectPropType', 'Seleccione el tipo...'),
            saleType: t('agent.propForm.saleType', 'Modalidad de Negocio *'),
            selectSaleType: t('agent.propForm.selectSaleType', 'Seleccione la modalidad...'),
            price: t('agent.propForm.price', 'Precio (RD$) *'),
            bedrooms: t('agent.propForm.bedrooms', 'Habitaciones'),
            bathrooms: t('agent.propForm.bathrooms', 'Baños'),
            sqm: t('agent.propForm.sqm', 'Metros² (m²)'),
            separationAmount: t('agent.propForm.separationAmount', 'Monto de Separación (RD$) *'),
            downPaymentPercent: t('agent.propForm.downPaymentPercent', 'Porcentaje Inicial Requerido (%) *'),
            province: t('agent.propForm.province', 'Provincia *'),
            selectProvince: t('agent.propForm.selectProvince', 'Seleccione la provincia...'),
            municipality: t('agent.propForm.municipality', 'Municipio *'),
            selectMunicipality: t('agent.propForm.selectMunicipality', 'Seleccione el municipio...'),
            selectProvinceFirst: t('agent.propForm.selectProvinceFirst', 'Primero seleccione la provincia'),
            sector: t('agent.propForm.sector', 'Sector / Barrio *'),
            sectorPlaceholder: 'Ej: Piantini, Naco, Bella Vista...',
            fullAddress: t('agent.propForm.fullAddress', 'Dirección Completa *'),
            fullAddressPlaceholder: 'Ej: Av. Winston Churchill No. 35, Edificio Vista del Sol, Apto. 6B',
            description: t('agent.propForm.description', 'Descripción Completa'),
            descriptionPlaceholder: 'Describe las características atractivas del inmueble, acabados, cercanías a colegios y plazas comerciales...',
          }}
        />

        <PropertyAmenitiesSection
          title={t('agent.propForm.amenitiesTitle', 'Amenidades y Mejoras Incluidas')}
          improvements={improvements}
          selectedIds={selectedImprovements}
          onToggle={handleToggleImprovement}
        />

        <PropertyVirtualToursSection
          title={t('agent.propForm.virtualToursTitle', 'Enlaces de Tours Multimedia')}
          videoLabel={t('agent.propForm.videoTour', 'Enlace a Video Tour (YouTube / Vimeo)')}
          tour360Label={t('agent.propForm.virtualTour360', 'Enlace a Recorrido Virtual 360° (Matterport / Kuula)')}
          videoTourUrl={form.videoTourUrl ?? ''}
          virtualTour360Url={form.virtualTour360Url ?? ''}
          onVideoChange={(val) => setForm((prev) => ({ ...prev, videoTourUrl: val }))}
          onTour360Change={(val) => setForm((prev) => ({ ...prev, virtualTour360Url: val }))}
        />

        {error && (
          <div className="p-4 bg-rose-50 dark:bg-rose-950/40 rounded-2xl border border-rose-200 dark:border-rose-800/60 text-xs text-rose-700 dark:text-rose-300 flex items-center gap-2 font-semibold">
            <AlertCircle className="w-5 h-5 shrink-0 text-rose-600 dark:text-rose-400" />
            <span>{error}</span>
          </div>
        )}

        <div className="flex justify-end gap-3 pt-4">
          <button type="button" onClick={() => navigate('/agent/properties')} className="px-6 py-3 rounded-xl border border-slate-200 dark:border-slate-700 font-bold text-xs text-slate-600 dark:text-slate-300 hover:bg-slate-100 dark:hover:bg-slate-800">
            {t('agent.propForm.cancel', 'Cancelar')}
          </button>
          <button type="submit" disabled={isSubmitting} className="px-8 py-3 bg-emerald-600 hover:bg-emerald-700 disabled:opacity-50 text-white font-extrabold text-xs sm:text-sm rounded-xl shadow-lg shadow-emerald-600/30 transition-all">
            {isSubmitting ? t('agent.propForm.saving', 'Guardando Inmueble...') : isEditing ? t('agent.propForm.saveChanges', 'Guardar Cambios') : t('agent.propForm.publishBtn', 'Publicar Inmueble en Catálogo')}
          </button>
        </div>
      </form>
    </div>
  );
};
