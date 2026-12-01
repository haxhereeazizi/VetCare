using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Constants;
using VetCare.Data;
using VetCare.Models;
using VetCare.ViewModels;

namespace VetCare.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class AdminClinicHoursController : Controller
{
    private readonly ApplicationDbContext _context;

    private static readonly DayOfWeek[] OrderedDays =
    {
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday,
        DayOfWeek.Saturday,
        DayOfWeek.Sunday
    };

    public AdminClinicHoursController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: AdminClinicHours
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var existingHours = await _context.ClinicWorkingHours
            .AsNoTracking()
            .ToDictionaryAsync(h => h.DayOfWeek);

        var model = new ClinicWorkingHoursViewModel();

        foreach (var day in OrderedDays)
        {
            if (existingHours.TryGetValue(day, out var hour))
            {
                model.Days.Add(new ClinicWorkingHourItemViewModel
                {
                    DayOfWeek = hour.DayOfWeek,
                    OpeningTime = hour.OpeningTime,
                    ClosingTime = hour.ClosingTime,
                    IsOpen = hour.IsOpen
                });
            }
            else
            {
                model.Days.Add(new ClinicWorkingHourItemViewModel
                {
                    DayOfWeek = day,

                    OpeningTime = day == DayOfWeek.Saturday
                        ? new TimeOnly(10, 0)
                        : new TimeOnly(9, 0),

                    ClosingTime = day == DayOfWeek.Saturday
                        ? new TimeOnly(14, 0)
                        : new TimeOnly(18, 0),

                    IsOpen = day != DayOfWeek.Sunday
                });
            }
        }

        return View(model);
    }

    // POST: AdminClinicHours
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(
        ClinicWorkingHoursViewModel model)
    {
        var submittedDays = model.Days
            .Select(d => d.DayOfWeek)
            .ToHashSet();

        if (model.Days.Count != 7 ||
            !submittedDays.SetEquals(OrderedDays))
        {
            return BadRequest(
                "Exactly seven unique days must be submitted.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        // Protect existing appointments and availabilities
        await ValidateScheduleChangesAsync(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var existingHours = await _context.ClinicWorkingHours
            .ToDictionaryAsync(h => h.DayOfWeek);

        foreach (var day in model.Days)
        {
            if (existingHours.TryGetValue(
                day.DayOfWeek, out var existingHour))
            {
                existingHour.OpeningTime = day.OpeningTime;
                existingHour.ClosingTime = day.ClosingTime;
                existingHour.IsOpen = day.IsOpen;
            }
            else
            {
                var newHour = new ClinicWorkingHour
                {
                    DayOfWeek = day.DayOfWeek,
                    OpeningTime = day.OpeningTime,
                    ClosingTime = day.ClosingTime,
                    IsOpen = day.IsOpen
                };

                _context.ClinicWorkingHours.Add(newHour);
            }
        }

        try
        {
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                "Clinic working hours updated successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            ModelState.AddModelError(
                string.Empty,
                "An error occurred while saving working hours.");

            return View(model);
        }
    }

    // Validate schedule changes
    private async Task ValidateScheduleChangesAsync(
        ClinicWorkingHoursViewModel model)
    {
        var clinicNow = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"));

        var appointments = await _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.EndTime > clinicNow &&
                (a.Status == AppointmentStatus.Pending ||
                 a.Status == AppointmentStatus.Approved))
            .ToListAsync();

        var availabilities = await _context.Availabilities
            .AsNoTracking()
            .Where(a => a.IsActive)
            .ToListAsync();

        foreach (var day in model.Days)
        {
            var dayAppointments = appointments
                .Where(a =>
                    a.StartTime.DayOfWeek == day.DayOfWeek);

            var invalidAppointment = dayAppointments
                .Any(a =>
                    !day.IsOpen ||
                    TimeOnly.FromDateTime(a.StartTime)
                        < day.OpeningTime ||
                    TimeOnly.FromDateTime(a.EndTime)
                        > day.ClosingTime);

            if (invalidAppointment)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Working hours for {day.DayOfWeek} " +
                    "cannot be changed because existing " +
                    "appointments would be affected.");
            }

            var invalidAvailability = availabilities
                .Any(a =>
                    a.DayOfWeek == day.DayOfWeek &&
                    (!day.IsOpen ||
                     a.StartTime < day.OpeningTime ||
                     a.EndTime > day.ClosingTime));

            if (invalidAvailability)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Working hours for {day.DayOfWeek} " +
                    "conflict with active veterinarian availability. " +
                    "Update veterinarian availability first.");
            }
        }
    }
}