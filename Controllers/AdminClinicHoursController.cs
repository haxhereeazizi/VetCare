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
}