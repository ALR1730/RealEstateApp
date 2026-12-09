import { useState, useEffect, useCallback } from 'react';
import type React from 'react';
import { catalogsService, provincesService } from '../../../api/services';
import type { Improvement, Property, PropertyType, SaleType } from '../../../types';
import { logger } from '../../../utils/logger';
import type { PropertyFormValues } from './PropertyCoreFieldsSection';

interface UsePropertyFormOptions {
  id?: string;
  maxPhotos: number;
  defaultSector: string;
  includeCoordinatesAndMedia?: boolean;
  loadPropertyById: (id: string) => Promise<Property>;
}

export function buildPropertyFormData(
  form: PropertyFormValues,
  selectedImprovements: number[],
  files: File[],
  options: { includeCoordinatesAndMedia?: boolean; editPublicId?: string },
): FormData {
  const formData = new FormData();
  formData.append('Name', form.name.trim());
  formData.append('PropertyTypeId', form.propertyTypeId);
  formData.append('SaleTypeId', form.saleTypeId);
  formData.append('Price', form.price);
  formData.append('Currency', 'DOP');
  formData.append('Rooms', form.bedrooms || '0');
  formData.append('Bathrooms', form.bathrooms || '0');
  formData.append('SizeInMeters', form.landSizeMeters || '1');
  formData.append('Description', form.description);
  formData.append('ProvinceId', form.provinceId);
  formData.append('MunicipalityId', form.municipalityId);
  formData.append('Sector', form.sector);
  formData.append('FullAddress', form.fullAddress.trim());
  formData.append('MontoSeparacion', form.montoSeparacion);
  formData.append('PorcentajeInicialRequerido', form.porcentajeInicialRequerido);

  if (options.includeCoordinatesAndMedia) {
    formData.append('Latitude', form.latitude ?? '18.4861');
    formData.append('Longitude', form.longitude ?? '-69.9312');
    formData.append('VideoUrl', form.videoTourUrl ?? '');
    formData.append('Tour360Url', form.virtualTour360Url ?? '');
  }

  selectedImprovements.forEach((impId) => formData.append('ImprovementIds', String(impId)));
  files.forEach((file) => formData.append('Files', file));
  if (options.editPublicId) {
    formData.append('PublicId', options.editPublicId);
  }
  return formData;
}

export function usePropertyForm({
  id,
  maxPhotos,
  defaultSector,
  includeCoordinatesAndMedia = false,
  loadPropertyById,
}: UsePropertyFormOptions) {
  const isEditing = Boolean(id);
  const [propertyTypes, setPropertyTypes] = useState<PropertyType[]>([]);
  const [saleTypes, setSaleTypes] = useState<SaleType[]>([]);
  const [improvements, setImprovements] = useState<Improvement[]>([]);
  const [provinces, setProvinces] = useState<{ id: number; name: string }[]>([]);
  const [municipalities, setMunicipalities] = useState<{ id: number; name: string }[]>([]);
  const [selectedImprovements, setSelectedImprovements] = useState<number[]>([]);
  const [files, setFiles] = useState<File[]>([]);
  const [previews, setPreviews] = useState<string[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [form, setForm] = useState<PropertyFormValues>({
    propertyTypeId: '', saleTypeId: '', name: '', price: '', landSizeMeters: '', bedrooms: '',
    bathrooms: '', description: '', provinceId: '', municipalityId: '', sector: defaultSector,
    fullAddress: '', montoSeparacion: '', porcentajeInicialRequerido: '',
    ...(includeCoordinatesAndMedia ? { latitude: '18.4861', longitude: '-69.9312', videoTourUrl: '', virtualTour360Url: '' } : {}),
  });

  const handleProvinceChange = useCallback(async (provinceId: string) => {
    setForm((prev) => ({ ...prev, provinceId, municipalityId: '' }));
    setMunicipalities([]);
    if (!provinceId) return;
    try {
      setMunicipalities(await provincesService.getMunicipalities(Number(provinceId)));
    } catch (err) {
      logger.error('Error loading municipalities:', err);
    }
  }, []);

  useEffect(() => {
    const loadCatalogs = async () => {
      try {
        setIsLoading(true);
        const [pt, st, imp, provs] = await Promise.all([
          catalogsService.getPropertyTypes(),
          catalogsService.getSaleTypes(),
          catalogsService.getImprovements(),
          provincesService.getAll(),
        ]);
        setPropertyTypes(pt);
        setSaleTypes(st);
        setImprovements(imp);
        setProvinces(provs);

        if (isEditing && id) {
          const prop = await loadPropertyById(id);
          if (prop) {
            const matchedProvince = provs.find((p) => p.name === prop.provinceName);
            const provinceId = matchedProvince ? String(matchedProvince.id) : '';
            let matchedMunicipality = '';
            if (provinceId) {
              try {
                const muns = await provincesService.getMunicipalities(Number(provinceId));
                setMunicipalities(muns);
                const match = muns.find((m) => m.name === prop.municipalityName);
                if (match) matchedMunicipality = String(match.id);
              } catch (err) {
                logger.error('Error loading municipalities:', err);
              }
            }
            setForm({
              propertyTypeId: String(prop.propertyTypeId),
              saleTypeId: String(prop.saleTypeId),
              name: prop.name || '',
              price: String(prop.price),
              landSizeMeters: String(prop.landSizeMeters ?? prop.sizeInMeters ?? ''),
              bedrooms: String(prop.bedrooms ?? prop.rooms ?? ''),
              bathrooms: String(prop.bathrooms ?? ''),
              description: prop.description || '',
              provinceId,
              municipalityId: matchedMunicipality,
              sector: prop.sector || defaultSector,
              fullAddress: prop.fullAddress || '',
              montoSeparacion: prop.montoSeparacion != null ? String(prop.montoSeparacion) : '',
              porcentajeInicialRequerido: prop.porcentajeInicialRequerido != null ? String(prop.porcentajeInicialRequerido) : '',
              ...(includeCoordinatesAndMedia
                ? {
                    latitude: prop.latitude != null ? String(prop.latitude) : '18.4861',
                    longitude: prop.longitude != null ? String(prop.longitude) : '-69.9312',
                    videoTourUrl: prop.videoTourUrl || prop.videoUrl || '',
                    virtualTour360Url: prop.virtualTour360Url || prop.tour360Url || '',
                  }
                : {}),
            });
            setSelectedImprovements(prop.improvements?.map((i: Improvement | number) => (typeof i === 'number' ? i : i.id)) || []);
            if (prop.images) {
              setPreviews(prop.images.map((i: { imageUrl?: string } | string) => (typeof i === 'string' ? i : i.imageUrl || '')));
            }
          }
        }
      } catch (err) {
        logger.error('Error loading catalogs:', err);
      } finally {
        setIsLoading(false);
      }
    };
    loadCatalogs();
  }, [id, isEditing, defaultSector, includeCoordinatesAndMedia, loadPropertyById]);

  const handleFileSelect = (e: React.ChangeEvent<HTMLInputElement>) => {
    if (!e.target.files) return;
    const combined = [...files, ...Array.from(e.target.files)].slice(0, maxPhotos);
    setFiles(combined);
    setPreviews(combined.map((f) => URL.createObjectURL(f)));
  };

  const handleRemoveFile = (index: number) => {
    const newFiles = files.filter((_, i) => i !== index);
    setFiles(newFiles);
    setPreviews(newFiles.map((f) => URL.createObjectURL(f)));
  };

  const handleToggleImprovement = (impId: number) => {
    setSelectedImprovements((prev) => (prev.includes(impId) ? prev.filter((val) => val !== impId) : [...prev, impId]));
  };

  return {
    isEditing, propertyTypes, saleTypes, improvements, provinces, municipalities,
    selectedImprovements, files, previews, isLoading, form, setForm,
    handleProvinceChange, handleFileSelect, handleRemoveFile, handleToggleImprovement,
  };
}
