using VetCare.DTOs;

namespace VetCare.Services.Interfaces;

public interface IAppointmentService
{
    Task<AppointmentResult> CreateAsync(
        string ownerId,
        AppointmentRequest request);

    Task<AppointmentResult> UpdateAsync(
        string ownerId,
        int appointmentId,
        AppointmentRequest request);

    Task<AppointmentResult> CancelAsync(
        string ownerId,
        int appointmentId);

    Task<AppointmentResult> DeleteAsync(
        string ownerId,
        int appointmentId);
}