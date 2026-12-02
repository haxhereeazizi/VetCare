using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.DTOs;
using VetCare.Models;
using VetCare.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using VetCare.Constants;

namespace VetCare.Services;

public class AppointmentService : IAppointmentService
{
   private readonly ApplicationDbContext _context;
private readonly UserManager<ApplicationUser> _userManager;

public AppointmentService(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager)
{
    _context = context;
    _userManager = userManager;
}

    // CREATE
    public async Task<AppointmentResult> CreateAsync(
        string ownerId,
        AppointmentRequest request)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var (error, service, startTime, endTime) =
            await ValidateAppointmentAsync(ownerId, request);

        if (error != null)
            return AppointmentResult.Fail(error);

        var appointment = new Appointment
        {
            PetId = request.PetId,
            ServiceId = request.ServiceId,
            VeterinarianId = request.VeterinarianId,
            StartTime = startTime,
            EndTime = endTime,
            Price = service!.Price,
            DurationInMinutes = service.DurationInMinutes,
            Notes = request.Notes?.Trim(),
            Status = AppointmentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            _context.Appointments.Add(appointment);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return AppointmentResult.Ok(
                appointment.Id,
                "Appointment created successfully.");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            return AppointmentResult.Fail(
                "The appointment could not be created. Please try again.");
        }
    }

    // UPDATE
    public async Task<AppointmentResult> UpdateAsync(
        string ownerId,
        int appointmentId,
        AppointmentRequest request)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a =>
                a.Id == appointmentId &&
                a.Pet.OwnerId == ownerId);

        if (appointment == null)
            return AppointmentResult.Fail(
                "Appointment not found.");

        if (appointment.Status != AppointmentStatus.Pending)
            return AppointmentResult.Fail(
                "Only pending appointments can be edited.");

        if (appointment.StartTime <= GetClinicNow())
            return AppointmentResult.Fail(
                "Past or ongoing appointments cannot be edited.");

        var (error, service, startTime, endTime) =
            await ValidateAppointmentAsync(
                ownerId,
                request,
                appointmentId);

        if (error != null)
            return AppointmentResult.Fail(error);

        appointment.PetId = request.PetId;
        appointment.ServiceId = request.ServiceId;
        appointment.VeterinarianId = request.VeterinarianId;
        appointment.StartTime = startTime;
        appointment.EndTime = endTime;
        appointment.Price = service!.Price;
        appointment.DurationInMinutes = service.DurationInMinutes;
        appointment.Notes = request.Notes?.Trim();

        try
        {
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return AppointmentResult.Ok(
                appointment.Id,
                "Appointment updated successfully.");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            return AppointmentResult.Fail(
                "The appointment could not be updated. Please try again.");
        }
    }

    // CANCEL
    public async Task<AppointmentResult> CancelAsync(
        string ownerId,
        int appointmentId)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a =>
                a.Id == appointmentId &&
                a.Pet.OwnerId == ownerId);

        if (appointment == null)
            return AppointmentResult.Fail(
                "Appointment not found.");

        if (appointment.Status != AppointmentStatus.Pending &&
            appointment.Status != AppointmentStatus.Approved)
        {
            return AppointmentResult.Fail(
                "Only pending or approved appointments can be cancelled.");
        }

        if (appointment.StartTime <= GetClinicNow())
            return AppointmentResult.Fail(
                "Past or ongoing appointments cannot be cancelled.");

        appointment.Status = AppointmentStatus.Cancelled;

        try
        {
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return AppointmentResult.Ok(
                appointment.Id,
                "Appointment cancelled successfully.");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            return AppointmentResult.Fail(
                "The appointment could not be cancelled.");
        }
    }

    // DELETE
    public async Task<AppointmentResult> DeleteAsync(
        string ownerId,
        int appointmentId)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.Serializable);

        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a =>
                a.Id == appointmentId &&
                a.Pet.OwnerId == ownerId);

        if (appointment == null)
            return AppointmentResult.Fail(
                "Appointment not found.");

        if (appointment.Status != AppointmentStatus.Pending)
            return AppointmentResult.Fail(
                "Only pending appointments can be deleted.");

        if (appointment.StartTime <= GetClinicNow())
            return AppointmentResult.Fail(
                "Past or ongoing appointments cannot be deleted.");

        var hasMedicalRecord = await _context.MedicalRecords
            .AnyAsync(m => m.AppointmentId == appointmentId);

        if (hasMedicalRecord)
            return AppointmentResult.Fail(
                "Appointments with medical records cannot be deleted.");

        try
        {
            _context.Appointments.Remove(appointment);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return AppointmentResult.Ok(
                appointmentId,
                "Appointment deleted successfully.");
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            return AppointmentResult.Fail(
                "The appointment could not be deleted.");
        }
    }

    // SHARED VALIDATION
    // APPROVE
public async Task<AppointmentResult> ApproveAsync(
    string userId,
    int appointmentId)
{
    return await ChangeAppointmentStatusAsync(
        userId,
        appointmentId,
        AppointmentStatus.Approved);
}

// REJECT
public async Task<AppointmentResult> RejectAsync(
    string userId,
    int appointmentId)
{
    return await ChangeAppointmentStatusAsync(
        userId,
        appointmentId,
        AppointmentStatus.Rejected);
}

// SHARED STATUS MANAGEMENT
private async Task<AppointmentResult> ChangeAppointmentStatusAsync(
    string userId,
    int appointmentId,
    AppointmentStatus newStatus)
{
    await using var transaction =
        await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);

    var appointment = await FindManageableAppointmentAsync(
        userId,
        appointmentId,
        allowAdmin: true);

    if (appointment == null)
        return AppointmentResult.Fail(
            "Appointment not found.");

    if (appointment.Status != AppointmentStatus.Pending)
        return AppointmentResult.Fail(
            "Only pending appointments can be approved or rejected.");

    if (newStatus != AppointmentStatus.Approved &&
        newStatus != AppointmentStatus.Rejected)
    {
        return AppointmentResult.Fail(
            "Invalid appointment status.");
    }

    if (newStatus == AppointmentStatus.Approved &&
        appointment.StartTime <= GetClinicNow())
    {
        return AppointmentResult.Fail(
            "Past or ongoing appointments cannot be approved.");
    }

    appointment.Status = newStatus;

    try
    {
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        var message = newStatus == AppointmentStatus.Approved
            ? "Appointment approved successfully."
            : "Appointment rejected successfully.";

        return AppointmentResult.Ok(
            appointment.Id,
            message);
    }
    catch (DbUpdateException)
    {
        await transaction.RollbackAsync();

        _context.ChangeTracker.Clear();

        return AppointmentResult.Fail(
            "The appointment status could not be updated.");
    }
}

// APPOINTMENT MANAGEMENT AUTHORIZATION
private async Task<Appointment?> FindManageableAppointmentAsync(
    string userId,
    int appointmentId,
    bool allowAdmin)
{
    if (string.IsNullOrWhiteSpace(userId))
        return null;

    var user = await _userManager.FindByIdAsync(userId);

    if (user == null)
        return null;

    var query = _context.Appointments
        .Include(a => a.Veterinarian)
        .Include(a => a.MedicalRecord)
        .AsQueryable();

    if (allowAdmin &&
        await _userManager.IsInRoleAsync(
            user, RoleNames.Admin))
    {
        return await query.FirstOrDefaultAsync(a =>
            a.Id == appointmentId);
    }

    if (!await _userManager.IsInRoleAsync(
            user, RoleNames.Veterinarian))
    {
        return null;
    }

    return await query.FirstOrDefaultAsync(a =>
        a.Id == appointmentId &&
        a.Veterinarian.UserId == userId);
}

// COMPLETE APPOINTMENT
public async Task<AppointmentResult> CompleteAsync(
    string userId,
    int appointmentId,
    MedicalRecordRequest request)
{
    await using var transaction =
        await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);

    var appointment = await FindManageableAppointmentAsync(
        userId,
        appointmentId,
        allowAdmin: false);

    if (appointment == null)
        return AppointmentResult.Fail(
            "Appointment not found.");

    if (appointment.Status != AppointmentStatus.Approved)
        return AppointmentResult.Fail(
            "Only approved appointments can be completed.");

    if (appointment.EndTime > GetClinicNow())
        return AppointmentResult.Fail(
            "The appointment has not ended yet.");

    if (appointment.MedicalRecord != null)
        return AppointmentResult.Fail(
            "A medical record already exists.");

    var validationError = ValidateMedicalRecord(request);

    if (validationError != null)
        return AppointmentResult.Fail(validationError);

    var medicalRecord = new MedicalRecord
    {
        AppointmentId = appointment.Id,
        Diagnosis = request.Diagnosis.Trim(),
        Treatment = request.Treatment?.Trim(),
        Notes = request.Notes?.Trim(),
        CreatedAt = DateTime.UtcNow
    };

    try
    {
        _context.MedicalRecords.Add(medicalRecord);

        appointment.Status = AppointmentStatus.Completed;

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return AppointmentResult.Ok(
            appointment.Id,
            "Appointment completed and medical record created successfully.");
    }
    catch (DbUpdateException)
    {
        await transaction.RollbackAsync();

        _context.ChangeTracker.Clear();

        return AppointmentResult.Fail(
            "The appointment could not be completed.");
    }
}

// UPDATE MEDICAL RECORD
public async Task<AppointmentResult> UpdateMedicalRecordAsync(
    string userId,
    int appointmentId,
    MedicalRecordRequest request)
{
    await using var transaction =
        await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable);

    var appointment = await FindManageableAppointmentAsync(
        userId,
        appointmentId,
        allowAdmin: false);

    if (appointment == null)
        return AppointmentResult.Fail(
            "Appointment not found.");

    if (appointment.Status != AppointmentStatus.Completed)
        return AppointmentResult.Fail(
            "Only completed appointments have editable medical records.");

    if (appointment.MedicalRecord == null)
        return AppointmentResult.Fail(
            "Medical record not found.");

    var validationError = ValidateMedicalRecord(request);

    if (validationError != null)
        return AppointmentResult.Fail(validationError);

    appointment.MedicalRecord.Diagnosis =
        request.Diagnosis.Trim();

    appointment.MedicalRecord.Treatment =
        request.Treatment?.Trim();

    appointment.MedicalRecord.Notes =
        request.Notes?.Trim();

    try
    {
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return AppointmentResult.Ok(
            appointment.Id,
            "Medical record updated successfully.");
    }
    catch (DbUpdateException)
    {
        await transaction.RollbackAsync();

        _context.ChangeTracker.Clear();

        return AppointmentResult.Fail(
            "The medical record could not be updated.");
    }
}

// MEDICAL RECORD VALIDATION
private static string? ValidateMedicalRecord(
    MedicalRecordRequest request)
{
    if (request == null)
        return "Medical record information is required.";

    var validationResults = new List<ValidationResult>();

    var isValid = Validator.TryValidateObject(
        request,
        new ValidationContext(request),
        validationResults,
        validateAllProperties: true);

    if (!isValid)
    {
        return string.Join(
            " ",
            validationResults.Select(r => r.ErrorMessage));
    }

    if (string.IsNullOrWhiteSpace(request.Diagnosis))
        return "Diagnosis is required.";

    return null;
}
    private async Task<(
        string? Error,
        Service? Service,
        DateTime StartTime,
        DateTime EndTime)> ValidateAppointmentAsync(
            string ownerId,
            AppointmentRequest request,
            int? excludedAppointmentId = null)
    {
        // 1. Validate request
        if (string.IsNullOrWhiteSpace(ownerId))
            return ("Authentication is required.", null, default, default);

        var validationResults = new List<ValidationResult>();

        var isValid = Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            validationResults,
            validateAllProperties: true);

        if (!isValid)
        {
            var message = string.Join(
                " ",
                validationResults.Select(r => r.ErrorMessage));

            return (message, null, default, default);
        }

        // 2. Validate pet ownership
        var ownsPet = await _context.Pets
            .AnyAsync(p =>
                p.Id == request.PetId &&
                p.OwnerId == ownerId);

        if (!ownsPet)
            return ("Pet not found.", null, default, default);

        // 3. Validate service
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.Id == request.ServiceId &&
                s.IsActive);

        if (service == null)
            return (
                "The selected service is not available.",
                null, default, default);

        if (service.DurationInMinutes < 1 ||
            service.DurationInMinutes > 480 ||
            service.Price < 0 ||
            service.Price > 1000000)
        {
            return (
                "The selected service has invalid settings.",
                null, default, default);
        }

        // 4. Validate veterinarian
        var veterinarianExists = await _context.Veterinarians
            .AnyAsync(v => v.Id == request.VeterinarianId);

        if (!veterinarianExists)
            return (
                "Veterinarian not found.",
                null, default, default);

        // 5. Validate veterinarian-service relationship
        var providesService = await _context.VeterinarianServices
            .AnyAsync(vs =>
                vs.VeterinarianId == request.VeterinarianId &&
                vs.ServiceId == request.ServiceId);

        if (!providesService)
            return (
                "The selected veterinarian does not provide this service.",
                null, default, default);

        // 6. Calculate appointment times
        var startTime = request.AppointmentDate!.Value.Date
            .Add(request.StartTime!.Value.ToTimeSpan());

        if (startTime <= GetClinicNow())
            return (
                "Appointment must be scheduled in the future.",
                null, default, default);

        if (startTime > DateTime.MaxValue.AddMinutes(
                -service.DurationInMinutes))
        {
            return (
                "Invalid appointment date.",
                null, default, default);
        }

        var endTime = startTime.AddMinutes(
            service.DurationInMinutes);

        if (startTime.Date != endTime.Date)
            return (
                "Appointments cannot continue into the next day.",
                null, default, default);

        var dayOfWeek = startTime.DayOfWeek;

        var start = TimeOnly.FromDateTime(startTime);
        var end = TimeOnly.FromDateTime(endTime);

        // 7. Validate clinic working hours
        var clinicHour = await _context.ClinicWorkingHours
            .AsNoTracking()
            .FirstOrDefaultAsync(h =>
                h.DayOfWeek == dayOfWeek);

        if (clinicHour == null || !clinicHour.IsOpen)
            return (
                "The clinic is closed on the selected day.",
                null, default, default);

        if (start < clinicHour.OpeningTime ||
            end > clinicHour.ClosingTime)
        {
            return (
                $"Appointment must be within clinic working hours " +
                $"({clinicHour.OpeningTime:HH:mm} - " +
                $"{clinicHour.ClosingTime:HH:mm}).",
                null, default, default);
        }

        // 8. Validate veterinarian availability
        var availabilities = await _context.Availabilities
            .AsNoTracking()
            .Where(a =>
                a.VeterinarianId == request.VeterinarianId &&
                a.DayOfWeek == dayOfWeek &&
                a.IsActive)
            .ToListAsync();

        var isAvailable = availabilities.Any(a =>
            a.StartTime <= start &&
            a.EndTime >= end);

        if (!isAvailable)
            return (
                "The veterinarian is not available for the selected time.",
                null, default, default);

        // 9. Check appointment overlaps
        var query = _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.Status != AppointmentStatus.Rejected &&
                a.Status != AppointmentStatus.Cancelled);

        if (excludedAppointmentId.HasValue)
        {
            query = query.Where(a =>
                a.Id != excludedAppointmentId.Value);
        }

        var veterinarianHasOverlap = await query.AnyAsync(a =>
            a.VeterinarianId == request.VeterinarianId &&
            a.StartTime < endTime &&
            a.EndTime > startTime);

        if (veterinarianHasOverlap)
            return (
                "The veterinarian already has an appointment at this time.",
                null, default, default);

        // 10. Prevent overlapping appointments for the same pet
        var petHasOverlap = await query.AnyAsync(a =>
            a.PetId == request.PetId &&
            a.StartTime < endTime &&
            a.EndTime > startTime);

        if (petHasOverlap)
            return (
                "This pet already has an appointment at this time.",
                null, default, default);

        return (null, service, startTime, endTime);
    }

    // Clinic local time (Türkiye)
    private static DateTime GetClinicNow()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            "Europe/Istanbul");

        return TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            timeZone);
    }
}