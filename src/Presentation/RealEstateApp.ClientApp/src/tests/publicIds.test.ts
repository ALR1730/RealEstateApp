import { describe, it, expect, vi, beforeEach } from 'vitest';
import {
  propertiesService,
  documentsService,
  offersService,
  appointmentsService,
  subscriptionsService,
  adaptProperty,
} from '../api/services';
import { apiClient } from '../api/axiosClient';

describe('Public IDs Opacos (UUIDv7) — Contratos Frontend (services.ts)', () => {
  const samplePropertyPublicId = '01936b1a-7c00-7000-8000-000000000001';
  const sampleDocumentPublicId = '01936b1a-7c00-7000-8000-000000000002';
  const sampleOfferPublicId = '01936b1a-7c00-7000-8000-000000000003';
  const sampleAppointmentPublicId = '01936b1a-7c00-7000-8000-000000000004';
  const samplePlanPublicId = '01936b1a-7c00-7000-8000-000000000005';

  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('propertiesService.getById(publicId) llama GET /properties/${publicId}', async () => {
    const getSpy = vi.spyOn(apiClient, 'get').mockResolvedValue({
      data: {
        publicId: samplePropertyPublicId,
        name: 'Torre Piantini',
        status: 'Disponible',
        images: [],
      },
    });

    const property = await propertiesService.getById(samplePropertyPublicId);

    expect(getSpy).toHaveBeenCalledWith(`/properties/${samplePropertyPublicId}`);
    expect(property.publicId).toBe(samplePropertyPublicId);
    expect(property.id).toBe(samplePropertyPublicId);
  });

  it('propertiesService.getPriceHistory(publicId) llama GET /properties/${publicId}/price-history', async () => {
    const getSpy = vi.spyOn(apiClient, 'get').mockResolvedValue({
      data: [],
    });

    await propertiesService.getPriceHistory(samplePropertyPublicId);

    expect(getSpy).toHaveBeenCalledWith(`/properties/${samplePropertyPublicId}/price-history`);
  });

  it('documentsService.getByProperty(propertyPublicId) llama GET /documents/property/${propertyPublicId}', async () => {
    const getSpy = vi.spyOn(apiClient, 'get').mockResolvedValue({
      data: [],
    });

    await documentsService.getByProperty(samplePropertyPublicId);

    expect(getSpy).toHaveBeenCalledWith(`/documents/property/${samplePropertyPublicId}`);
  });

  it('documentsService.getDownloadUrl(documentPublicId) llama GET /documents/${documentPublicId}/download-url', async () => {
    const getSpy = vi.spyOn(apiClient, 'get').mockResolvedValue({
      data: { url: 'https://storage.example.com/signed-url?expires=900' },
    });

    const url = await documentsService.getDownloadUrl(sampleDocumentPublicId);

    expect(getSpy).toHaveBeenCalledWith(`/documents/${sampleDocumentPublicId}/download-url`);
    expect(url).toBe('https://storage.example.com/signed-url?expires=900');
  });

  it('documentsService.remove(documentPublicId) llama DELETE /documents/${documentPublicId}', async () => {
    const deleteSpy = vi.spyOn(apiClient, 'delete').mockResolvedValue({
      data: { success: true },
    });

    await documentsService.remove(sampleDocumentPublicId);

    expect(deleteSpy).toHaveBeenCalledWith(`/documents/${sampleDocumentPublicId}`);
  });

  it('offersService.acceptOffer(offerPublicId) llama POST /offers/${offerPublicId}/accept', async () => {
    const postSpy = vi.spyOn(apiClient, 'post').mockResolvedValue({
      data: { success: true },
    });

    await offersService.acceptOffer(sampleOfferPublicId);

    expect(postSpy).toHaveBeenCalledWith(`/offers/${sampleOfferPublicId}/accept`);
  });

  it('appointmentsService.confirmAppointment(appointmentPublicId) llama PATCH /appointments/${appointmentPublicId}/confirm', async () => {
    const patchSpy = vi.spyOn(apiClient, 'patch').mockResolvedValue({
      data: { success: true },
    });

    await appointmentsService.confirmAppointment(sampleAppointmentPublicId);

    expect(patchSpy).toHaveBeenCalledTimes(1);
    expect(patchSpy.mock.calls[0][0]).toBe(`/appointments/${sampleAppointmentPublicId}/confirm`);
  });

  it('subscriptionsService.upgrade(planPublicId, paymentMethodId, key) envía { planPublicId, paymentMethodId } con cabecera Idempotency-Key', async () => {
    const idempotencyKey = 'idem-upgrade-uuidv7-001';
    const postSpy = vi.spyOn(apiClient, 'post').mockResolvedValue({
      data: { success: true },
    });

    await subscriptionsService.upgrade(samplePlanPublicId, 'pm_card_visa', idempotencyKey);

    expect(postSpy).toHaveBeenCalledWith(
      '/subscriptions/upgrade',
      {
        planPublicId: samplePlanPublicId,
        paymentMethodId: 'pm_card_visa',
      },
      expect.objectContaining({
        headers: expect.objectContaining({
          'Idempotency-Key': idempotencyKey,
        }),
      })
    );
  });

  it('adaptProperty normaliza id a partir de publicId cuando el backend ya no envía id entero', () => {
    const rawFromApi = {
      publicId: samplePropertyPublicId,
      name: 'Villa Marina',
      status: 'Disponible',
      rooms: 4,
      sizeInMeters: 320,
      images: ['https://example.com/villa.jpg'],
    };

    const adapted = adaptProperty(rawFromApi);

    expect(adapted.publicId).toBe(samplePropertyPublicId);
    expect(adapted.id).toBe(samplePropertyPublicId);
    expect(adapted.bedrooms).toBe(4);
    expect(adapted.landSizeMeters).toBe(320);
    expect(adapted.status).toBe('Available');
    expect(adapted.images[0]).toEqual({
      id: 1,
      propertyId: samplePropertyPublicId,
      imageUrl: 'https://example.com/villa.jpg',
      isMain: true,
    });
  });
});
