using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.DTOs;
using VetCare.Models;
using VetCare.Services.Interfaces;

namespace VetCare.Services;

public class VaccinationService : IVaccinationService
{
    private readonly ApplicationDbContext _context;

    public VaccinationService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<VaccinationScheduleResult> GetScheduleAsync(
        string ownerId,
        int? petId = null,
        string? status = null)
    {
        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return Fail("Invalid user.");
        }

        var today = GetClinicToday();

        status = status?.Trim().ToLowerInvariant();

        if (status is not (
            null or "" or
            "overdue" or
            "today" or
            "upcoming" or
            "scheduled" or
            "not-scheduled"))
        {
            return Fail("Invalid vaccination status.");
        }

        // Only vaccinations belonging to the current owner
        var query = _context.Vaccinations
            .AsNoTracking()
            .Where(v => v.Pet.OwnerId == ownerId);

        // Validate pet ownership
        if (petId.HasValue)
        {
            var ownsPet = await _context.Pets
                .AnyAsync(p =>
                    p.Id == petId.Value &&
                    p.OwnerId == ownerId);

            if (!ownsPet)
            {
                return Fail("Pet not found.");
            }

            query = query.Where(v =>
                v.PetId == petId.Value);
        }

        // LINQ status filtering
        var tomorrow = today.AddDays(1);
        var upcomingLimit = today.AddDays(31);

        query = status switch
        {
            "overdue" => query.Where(v =>
                v.NextVaccinationDate.HasValue &&
                v.NextVaccinationDate.Value < today),

            "today" => query.Where(v =>
                v.NextVaccinationDate.HasValue &&
                v.NextVaccinationDate.Value >= today &&
                v.NextVaccinationDate.Value < tomorrow),

            "upcoming" => query.Where(v =>
                v.NextVaccinationDate.HasValue &&
                v.NextVaccinationDate.Value >= tomorrow &&
                v.NextVaccinationDate.Value < upcomingLimit),

            "scheduled" => query.Where(v =>
                v.NextVaccinationDate.HasValue &&
                v.NextVaccinationDate.Value >= upcomingLimit),

            "not-scheduled" => query.Where(v =>
                !v.NextVaccinationDate.HasValue),

            _ => query
        };

        // Retrieve vaccination records
        var vaccinations = await ProjectVaccinations(
            query.OrderByDescending(v => v.VaccinationDate)
                 .ThenByDescending(v => v.Id))
            .ToListAsync();

        // Calculate schedule information
        foreach (var vaccination in vaccinations)
        {
            CalculateScheduleStatus(vaccination, today);
        }

        return new VaccinationScheduleResult
        {
            Success = true,

            Message =
                "Vaccination schedule retrieved successfully.",

            TotalRecords = vaccinations.Count,

            OverdueCount = vaccinations.Count(v =>
                v.ScheduleStatus == "Overdue"),

            DueTodayCount = vaccinations.Count(v =>
                v.ScheduleStatus == "Due Today"),

            UpcomingCount = vaccinations.Count(v =>
                v.ScheduleStatus == "Upcoming"),

            ScheduledCount = vaccinations.Count(v =>
                v.ScheduleStatus == "Scheduled"),

            NotScheduledCount = vaccinations.Count(v =>
                v.ScheduleStatus == "Not Scheduled"),

            Vaccinations = vaccinations
        };
    }

    public async Task<VaccinationDto?> GetVaccinationAsync(
        string ownerId,
        int vaccinationId)
    {
        if (string.IsNullOrWhiteSpace(ownerId) ||
            vaccinationId <= 0)
        {
            return null;
        }

        var query = _context.Vaccinations
            .AsNoTracking()
            .Where(v =>
                v.Id == vaccinationId &&
                v.Pet.OwnerId == ownerId);

        var vaccination = await ProjectVaccinations(query)
            .FirstOrDefaultAsync();

        if (vaccination == null)
        {
            return null;
        }

        CalculateScheduleStatus(
            vaccination,
            GetClinicToday());

        return vaccination;
    }

    private static IQueryable<VaccinationDto>
        ProjectVaccinations(IQueryable<Vaccination> query)
    {
        return query.Select(v => new VaccinationDto
        {
            Id = v.Id,

            PetId = v.PetId,

            PetName = v.Pet.Name,

            PetSpecies = v.Pet.Species,

            PetBreed = v.Pet.Breed,

            VeterinarianName =
                v.Veterinarian.User.FirstName + " " +
                v.Veterinarian.User.LastName,

            VaccineName = v.VaccineName,

            VaccinationDate = v.VaccinationDate,

            NextVaccinationDate = v.NextVaccinationDate,

            Notes = v.Notes
        });
    }

    private static void CalculateScheduleStatus(
        VaccinationDto vaccination,
        DateTime today)
    {
        if (!vaccination.NextVaccinationDate.HasValue)
        {
            vaccination.ScheduleStatus = "Not Scheduled";

            vaccination.DaysUntilNextVaccination = null;

            return;
        }

        var days = (
            vaccination.NextVaccinationDate.Value.Date -
            today
        ).Days;

        vaccination.DaysUntilNextVaccination = days;

        vaccination.ScheduleStatus = days switch
        {
            < 0 => "Overdue",

            0 => "Due Today",

            <= 30 => "Upcoming",

            _ => "Scheduled"
        };
    }

    private static VaccinationScheduleResult Fail(
        string message)
    {
        return new VaccinationScheduleResult
        {
            Success = false,
            Message = message
        };
    }

    private static DateTime GetClinicToday()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            "Europe/Istanbul");

        return TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            timeZone).Date;
    }
}