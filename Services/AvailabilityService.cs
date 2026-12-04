using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.DTOs;
using VetCare.Models;
using VetCare.Services.Interfaces;

namespace VetCare.Services;

public class AvailabilityService : IAvailabilityService
{
    private readonly ApplicationDbContext _context;

    private const int SlotIntervalMinutes = 15;

    public AvailabilityService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AvailableSlotsResult> GetAvailableSlotsAsync(
        int veterinarianId,
        int serviceId,
        DateTime date)
    {
        date = date.Date;

        var now = GetClinicNow();

        // Validate request
        if (veterinarianId <= 0 || serviceId <= 0)
        {
            return Fail("Invalid veterinarian or service ID.");
        }

        if (date < now.Date)
        {
            return Fail("Date cannot be in the past.");
        }

        if (date == DateTime.MaxValue.Date)
        {
            return Fail("Invalid appointment date.");
        }

        // Find active service
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.Id == serviceId &&
                s.IsActive);

        if (service == null)
        {
            return Fail("Active service not found.");
        }

        if (service.DurationInMinutes < 1 ||
            service.DurationInMinutes > 480 ||
            service.Price < 0 ||
            service.Price > 1000000)
        {
            return Fail("Invalid service configuration.");
        }

        // Check veterinarian
        var veterinarianExists = await _context.Veterinarians
            .AnyAsync(v => v.Id == veterinarianId);

        if (!veterinarianExists)
        {
            return Fail("Veterinarian not found.");
        }

        // Check service assignment
        var providesService = await _context.VeterinarianServices
            .AnyAsync(vs =>
                vs.VeterinarianId == veterinarianId &&
                vs.ServiceId == serviceId);

        if (!providesService)
        {
            return Fail(
                "The veterinarian does not provide this service.");
        }

        // Prepare successful result
        AvailableSlotsResult CreateResult(
            string message,
            List<AvailableSlotDto> slots)
        {
            return new AvailableSlotsResult
            {
                Success = true,
                Message = message,
                VeterinarianId = veterinarianId,
                ServiceId = serviceId,
                Date = date,
                DurationInMinutes = service.DurationInMinutes,
                Price = service.Price,
                Slots = slots
            };
        }

        // Check clinic working hours
        var clinicHours = await _context.ClinicWorkingHours
            .AsNoTracking()
            .FirstOrDefaultAsync(c =>
                c.DayOfWeek == date.DayOfWeek);

        if (clinicHours == null || !clinicHours.IsOpen)
        {
            return CreateResult(
                "The clinic is closed on this date.",
                new List<AvailableSlotDto>());
        }

        // Get veterinarian availability
        var availabilities = await _context.Availabilities
            .AsNoTracking()
            .Where(a =>
                a.VeterinarianId == veterinarianId &&
                a.DayOfWeek == date.DayOfWeek &&
                a.IsActive)
            .ToListAsync();

        if (availabilities.Count == 0)
        {
            return CreateResult(
                "The veterinarian is not available on this date.",
                new List<AvailableSlotDto>());
        }

        // Get existing appointments
        var nextDay = date.AddDays(1);

        var appointments = await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.VeterinarianId == veterinarianId &&
                a.Status != AppointmentStatus.Cancelled &&
                a.Status != AppointmentStatus.Rejected &&
                a.StartTime < nextDay &&
                a.EndTime > date)
            .Select(a => new
            {
                a.StartTime,
                a.EndTime
            })
            .ToListAsync();

        var slots = new List<AvailableSlotDto>();

        // Generate available time slots
        foreach (var availability in availabilities)
        {
            var openingTime =
                availability.StartTime > clinicHours.OpeningTime
                    ? availability.StartTime
                    : clinicHours.OpeningTime;

            var closingTime =
                availability.EndTime < clinicHours.ClosingTime
                    ? availability.EndTime
                    : clinicHours.ClosingTime;

            var windowStart = date.Add(
                openingTime.ToTimeSpan());

            var windowEnd = date.Add(
                closingTime.ToTimeSpan());

            var candidateStart = windowStart;

            while (candidateStart < windowEnd)
            {
                var candidateEnd = candidateStart.AddMinutes(
                    service.DurationInMinutes);

                // Service must fit inside the working interval
                if (candidateEnd > windowEnd)
                {
                    break;
                }

                // Check appointment overlap
                var hasConflict = appointments.Any(a =>
                    a.StartTime < candidateEnd &&
                    a.EndTime > candidateStart);

                // Only future and conflict-free slots
                if (candidateStart > now && !hasConflict)
                {
                    slots.Add(new AvailableSlotDto
                    {
                        StartTime = candidateStart,
                        EndTime = candidateEnd
                    });
                }

                candidateStart = candidateStart.AddMinutes(
                    SlotIntervalMinutes);
            }
        }

        // Remove duplicates and sort chronologically
        slots = slots
            .DistinctBy(s => s.StartTime)
            .OrderBy(s => s.StartTime)
            .ToList();

        return CreateResult(
            slots.Count > 0
                ? "Available time slots retrieved successfully."
                : "No available time slots found.",
            slots);
    }

    private static AvailableSlotsResult Fail(string message)
    {
        return new AvailableSlotsResult
        {
            Success = false,
            Message = message
        };
    }

    private static DateTime GetClinicNow()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            "Europe/Istanbul");

        return TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            timeZone);
    }
}