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

    // Appointment management
    Task<AppointmentResult> ApproveAsync(
        string userId,
        int appointmentId);

    Task<AppointmentResult> RejectAsync(
        string userId,
        int appointmentId);

    Task<AppointmentResult> CompleteAsync(
        string userId,
        int appointmentId,
        MedicalRecordRequest request);

    // Medical record management
    Task<AppointmentResult> UpdateMedicalRecordAsync(
        string userId,
        int appointmentId,
        MedicalRecordRequest request);
}