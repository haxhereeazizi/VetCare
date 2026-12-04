using VetCare.DTOs;

namespace VetCare.Services.Interfaces;

public interface IAvailabilityService
{
    Task<AvailableSlotsResult> GetAvailableSlotsAsync(
        int veterinarianId,
        int serviceId,
        DateTime date);
}