using System.ComponentModel;
using System.Globalization;
using Microsoft.AspNetCore.Identity;
using ModelContextProtocol.Server;
using VetCare.Constants;
using VetCare.DTOs;
using VetCare.Models;
using VetCare.Services.Interfaces;

namespace VetCare.MCP;

[McpServerToolType]
public class VetCareTools
{
    // Read tool: Available appointment slots
    [McpServerTool(
        Name = "uygun_saatler",
        ReadOnly = true)]
    [Description(
        "Returns available appointment time slots for a veterinarian, service and date.")]
    public static async Task<AvailableSlotsResult> GetAvailableSlotsAsync(
        IAvailabilityService availabilityService,

        [Description("The veterinarian ID.")]
        int veterinarianId,

        [Description("The service ID.")]
        int serviceId,

        [Description("Appointment date in yyyy-MM-dd format.")]
        string date)
    {
        if (!DateTime.TryParseExact(
            date,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var appointmentDate))
        {
            return new AvailableSlotsResult
            {
                Success = false,
                Message = "Invalid date. Use yyyy-MM-dd format."
            };
        }

        return await availabilityService.GetAvailableSlotsAsync(
            veterinarianId,
            serviceId,
            appointmentDate);
    }

    // Read tool: Vaccination schedule
    [McpServerTool(
        Name = "asi_takvimi",
        ReadOnly = true)]
    [Description(
        "Returns the authenticated pet owner's vaccination schedule, optionally filtered by pet and schedule status.")]
    public static async Task<VaccinationScheduleResult> GetVaccinationScheduleAsync(
        IVaccinationService vaccinationService,
        IHttpContextAccessor httpContextAccessor,
        UserManager<ApplicationUser> userManager,

        [Description("Optional pet ID belonging to the authenticated owner.")]
        int? petId = null,

        [Description(
            "Optional status: overdue, today, upcoming, scheduled or not-scheduled.")]
        string? status = null)
    {
        var user = httpContextAccessor.HttpContext?.User;

        if (user?.Identity?.IsAuthenticated != true ||
            !user.IsInRole(RoleNames.PetOwner))
        {
            return new VaccinationScheduleResult
            {
                Success = false,
                Message = "Unauthorized access."
            };
        }

        var ownerId = userManager.GetUserId(user);

        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return new VaccinationScheduleResult
            {
                Success = false,
                Message = "User identity could not be determined."
            };
        }

        if (petId.HasValue && petId.Value <= 0)
        {
            return new VaccinationScheduleResult
            {
                Success = false,
                Message = "Invalid pet ID."
            };
        }

        return await vaccinationService.GetScheduleAsync(
            ownerId,
            petId,
            status);
    }

    // Write tool: Create appointment
    [McpServerTool(
        Name = "randevu_olustur",
        ReadOnly = false,
        Destructive = false,
        Idempotent = false)]
    [Description(
        "Creates a pending appointment for the authenticated pet owner. Check available slots and obtain user confirmation before calling this tool.")]
    public static async Task<AppointmentResult> CreateAppointmentAsync(
        IAppointmentService appointmentService,
        IHttpContextAccessor httpContextAccessor,
        UserManager<ApplicationUser> userManager,

        [Description("The ID of a pet owned by the authenticated user.")]
        int petId,

        [Description("The service ID.")]
        int serviceId,

        [Description("The veterinarian ID.")]
        int veterinarianId,

        [Description("Appointment date in yyyy-MM-dd format.")]
        string date,

        [Description("Appointment start time in HH:mm format.")]
        string startTime,

        [Description("Optional appointment notes, maximum 500 characters.")]
        string? notes = null)
    {
        var user = httpContextAccessor.HttpContext?.User;

        if (user?.Identity?.IsAuthenticated != true ||
            !user.IsInRole(RoleNames.PetOwner))
        {
            return AppointmentResult.Fail(
                "Unauthorized access.");
        }

        var ownerId = userManager.GetUserId(user);

        if (string.IsNullOrWhiteSpace(ownerId))
        {
            return AppointmentResult.Fail(
                "User identity could not be determined.");
        }

        if (!DateTime.TryParseExact(
            date,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var appointmentDate))
        {
            return AppointmentResult.Fail(
                "Invalid date. Use yyyy-MM-dd format.");
        }

        if (!TimeOnly.TryParseExact(
            startTime,
            "HH:mm",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var appointmentStartTime))
        {
            return AppointmentResult.Fail(
                "Invalid start time. Use HH:mm format.");
        }

        var request = new AppointmentRequest
        {
            PetId = petId,
            ServiceId = serviceId,
            VeterinarianId = veterinarianId,
            AppointmentDate = appointmentDate,
            StartTime = appointmentStartTime,
            Notes = notes
        };

        return await appointmentService.CreateAsync(
            ownerId,
            request);
    }
}