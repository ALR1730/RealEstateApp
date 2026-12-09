using System.Collections.Generic;
using System.Threading.Tasks;
using RealEstateApp.Core.Application.DTOs.Appointment;

namespace RealEstateApp.Core.Application.Interfaces.Services
{
    public interface IAppointmentService
    {
        Task<AppointmentResponse?> GetByIdAsync(int id);
        Task<List<AppointmentResponse>> GetByClienteIdAsync(string clienteId);
        Task<List<AppointmentResponse>> GetByAgentIdAsync(string agentId);
        Task<List<AppointmentResponse>> GetByPropertyIdAsync(int propertyId);
        Task<AppointmentResponse> RequestAppointmentAsync(SaveAppointmentRequest vm, string clienteId);
        Task ConfirmAppointmentAsync(int appointmentId, string agentId, string? agentNotes = null);
        Task CancelAppointmentAsync(int appointmentId, string userId, string? reason = null);
        Task CompleteAppointmentAsync(int appointmentId, string agentId, string? agentNotes = null);
    }
}
