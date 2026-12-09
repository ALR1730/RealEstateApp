import { apiClient } from './axiosClient';
import type { Appointment, ChatMessage } from '../types';
import {
  type ApiRecord,
  type ApiResponse,
  combineDateAndTime,
  isGuidString,
} from './helpers';
import { adaptAppointment } from './adapters';

export const appointmentsService = {
  getMyAppointments: async (): Promise<Appointment[]> => {
    const res = await apiClient.get<ApiRecord[]>('/appointments/my-appointments');
    return (res.data || []).map(adaptAppointment);
  },

  requestAppointment: async (data: { propertyId: string; date: string; timeSlot: string; clientNotes?: string }): Promise<Appointment> => {
    const appointmentDate = combineDateAndTime(data.date, data.timeSlot);
    const res = await apiClient.post<ApiRecord>('/appointments', {
      propertyPublicId: data.propertyId,
      appointmentDate,
      comments: data.clientNotes ?? '',
    });
    return adaptAppointment(res.data);
  },

  confirmAppointment: async (publicId: string, notes?: string): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/appointments/${publicId}/confirm`, notes || null, {
      headers: { 'Content-Type': 'application/json' },
    });
    return res.data;
  },

  cancelAppointment: async (publicId: string, reason?: string): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/appointments/${publicId}/cancel`, reason || null, {
      headers: { 'Content-Type': 'application/json' },
    });
    return res.data;
  },

  completeAppointment: async (publicId: string, notes?: string): Promise<ApiResponse> => {
    const res = await apiClient.patch<ApiResponse>(`/appointments/${publicId}/complete`, notes || null, {
      headers: { 'Content-Type': 'application/json' },
    });
    return res.data;
  },
};

export const chatsService = {
  getConversations: async (): Promise<ChatMessage[]> => {
    const res = await apiClient.get<ChatMessage[]>('/chats/conversations');
    return res.data || [];
  },

  getThread: async (clientId: string, agentId: string, propertyId?: number | string): Promise<ChatMessage[]> => {
    const params = isGuidString(propertyId)
      ? { clientId, agentId, propertyPublicId: propertyId }
      : { clientId, agentId, propertyId };
    const res = await apiClient.get<ChatMessage[]>('/chats/thread', { params });
    return res.data || [];
  },

  sendMessage: async (data: { propertyId?: number | string; recipientId: string; messageContent: string }): Promise<ApiResponse> => {
    const payload = isGuidString(data.propertyId)
      ? { propertyPublicId: data.propertyId, recipientId: data.recipientId, messageContent: data.messageContent }
      : data;
    const res = await apiClient.post<ApiResponse>('/chats/send', payload);
    return res.data;
  },
};
