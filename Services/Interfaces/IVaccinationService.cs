using VetCare.DTOs;

namespace VetCare.Services.Interfaces;

public interface IVaccinationService
{
    Task<VaccinationScheduleResult> GetScheduleAsync(
        string ownerId,
        int? petId = null,
        string? status = null);

    Task<VaccinationDto?> GetVaccinationAsync(
        string ownerId,
        int vaccinationId);
}