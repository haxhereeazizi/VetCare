using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Constants;
using VetCare.Data;
using VetCare.Models;
using VetCare.ViewModels;

namespace VetCare.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class AdminAvailabilitiesController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminAvailabilitiesController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: AdminAvailabilities/Index?veterinarianId=1
    [HttpGet]
    public async Task<IActionResult> Index(int veterinarianId)
    {
        var veterinarian = await _context.Veterinarians
            .Include(v => v.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

        if (veterinarian == null)
        {
            return NotFound();
        }

        var availabilities = await _context.Availabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == veterinarianId)
            .ToListAsync();

        var model = new AvailabilityListViewModel
        {
            VeterinarianId = veterinarian.Id,

            VeterinarianName =
                $"{veterinarian.User.FirstName} {veterinarian.User.LastName}",

            Availabilities = availabilities
                .OrderBy(a => a.DayOfWeek == DayOfWeek.Sunday
                    ? 7 : (int)a.DayOfWeek)
                .ThenBy(a => a.StartTime)
                .ToList()
        };

        return View(model);
    }

    // GET: AdminAvailabilities/Create?veterinarianId=1
    [HttpGet]
    public async Task<IActionResult> Create(int veterinarianId)
    {
        var veterinarian = await _context.Veterinarians
            .Include(v => v.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

        if (veterinarian == null)
        {
            return NotFound();
        }

        var model = new AvailabilityViewModel
        {
            VeterinarianId = veterinarian.Id,

            VeterinarianName =
                $"{veterinarian.User.FirstName} {veterinarian.User.LastName}"
        };

        return View(model);
    }

    // POST: AdminAvailabilities/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        AvailabilityViewModel model)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var veterinarian = await _context.Veterinarians
            .Include(v => v.User)
            .FirstOrDefaultAsync(v =>
                v.Id == model.VeterinarianId);

        if (veterinarian == null)
        {
            return NotFound();
        }

        model.VeterinarianName =
            $"{veterinarian.User.FirstName} {veterinarian.User.LastName}";

        if (ModelState.IsValid)
        {
            await ValidateAvailabilityAsync(model);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var availability = new Availability
        {
            VeterinarianId = model.VeterinarianId,
            DayOfWeek = model.DayOfWeek,
            StartTime = model.StartTime,
            EndTime = model.EndTime,
            IsActive = model.IsActive
        };

        _context.Availabilities.Add(availability);

        try
        {
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                "Availability created successfully.";

            return RedirectToAction(nameof(Index), new
            {
                veterinarianId = model.VeterinarianId
            });
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            ModelState.AddModelError(
                string.Empty,
                "An error occurred while creating availability.");

            return View(model);
        }
    }

    // GET: AdminAvailabilities/Edit/5
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var availability = await _context.Availabilities
            .Include(a => a.Veterinarian)
            .ThenInclude(v => v.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (availability == null)
        {
            return NotFound();
        }

        var model = new AvailabilityViewModel
        {
            Id = availability.Id,

            VeterinarianId = availability.VeterinarianId,

            VeterinarianName =
                $"{availability.Veterinarian.User.FirstName} " +
                $"{availability.Veterinarian.User.LastName}",

            DayOfWeek = availability.DayOfWeek,
            StartTime = availability.StartTime,
            EndTime = availability.EndTime,
            IsActive = availability.IsActive
        };

        return View(model);
    }

    // POST: AdminAvailabilities/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id, AvailabilityViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var availability = await _context.Availabilities
            .Include(a => a.Veterinarian)
            .ThenInclude(v => v.User)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (availability == null)
        {
            return NotFound();
        }

        if (availability.VeterinarianId != model.VeterinarianId)
        {
            return BadRequest();
        }

        model.VeterinarianName =
            $"{availability.Veterinarian.User.FirstName} " +
            $"{availability.Veterinarian.User.LastName}";

        if (ModelState.IsValid)
        {
            await ValidateAvailabilityAsync(model, id);

            if (ModelState.IsValid &&
                !await PreservesAppointmentsAsync(availability, model))
            {
                ModelState.AddModelError(string.Empty,
                    "This change would affect existing appointments.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        availability.DayOfWeek = model.DayOfWeek;
        availability.StartTime = model.StartTime;
        availability.EndTime = model.EndTime;
        availability.IsActive = model.IsActive;

        try
        {
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                "Availability updated successfully.";

            return RedirectToAction(nameof(Index), new
            {
                veterinarianId = availability.VeterinarianId
            });
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            ModelState.AddModelError(
                string.Empty,
                "An error occurred while updating availability.");

            return View(model);
        }
    }

    // GET: AdminAvailabilities/Delete/5
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var availability = await _context.Availabilities
            .Include(a => a.Veterinarian)
            .ThenInclude(v => v.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (availability == null)
        {
            return NotFound();
        }

        return View(availability);
    }

    // POST: AdminAvailabilities/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();
        var availability = await _context.Availabilities
            .FirstOrDefaultAsync(a => a.Id == id);

        if (availability == null)
        {
            return NotFound();
        }

        var veterinarianId = availability.VeterinarianId;

        if (!await PreservesAppointmentsAsync(availability, null))
        {
            TempData["ErrorMessage"] =
                "This availability cannot be deleted because existing appointments would be affected.";
            return RedirectToAction(nameof(Index), new { veterinarianId });
        }

        try
        {
            _context.Availabilities.Remove(availability);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                "Availability deleted successfully.";
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            TempData["ErrorMessage"] =
                "An error occurred while deleting availability.";
        }

        return RedirectToAction(nameof(Index), new
        {
            veterinarianId
        });
    }

    // Ensure appointments remain covered after an edit or deletion.
    private async Task<bool> PreservesAppointmentsAsync(
        Availability current, AvailabilityViewModel? replacement)
    {
        if (!current.IsActive)
        {
            return true;
        }

        var clinicNow = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"));

        var appointments = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.VeterinarianId == current.VeterinarianId &&
                a.EndTime > clinicNow &&
                (a.Status == AppointmentStatus.Pending ||
                 a.Status == AppointmentStatus.Approved))
            .ToListAsync();

        var remaining = await _context.Availabilities
            .AsNoTracking()
            .Where(a => a.VeterinarianId == current.VeterinarianId &&
                a.Id != current.Id && a.IsActive)
            .ToListAsync();

        if (replacement is { IsActive: true })
        {
            remaining.Add(new Availability
            {
                VeterinarianId = current.VeterinarianId,
                DayOfWeek = replacement.DayOfWeek,
                StartTime = replacement.StartTime,
                EndTime = replacement.EndTime,
                IsActive = true
            });
        }

        foreach (var appointment in appointments)
        {
            var day = appointment.StartTime.DayOfWeek;
            var start = TimeOnly.FromDateTime(appointment.StartTime);
            var end = TimeOnly.FromDateTime(appointment.EndTime);

            if (day != current.DayOfWeek ||
                start < current.StartTime || end > current.EndTime)
            {
                continue;
            }

            if (!remaining.Any(a => a.DayOfWeek == day &&
                a.StartTime <= start && a.EndTime >= end))
            {
                return false;
            }
        }

        return true;
    }

    // Clinic hours and overlap validation
    private async Task ValidateAvailabilityAsync(
        AvailabilityViewModel model,
        int? excludedId = null)
    {
        if (!model.IsActive)
        {
            return;
        }

        var clinicHour = await _context.ClinicWorkingHours
            .AsNoTracking()
            .FirstOrDefaultAsync(h =>
                h.DayOfWeek == model.DayOfWeek);

        if (clinicHour == null || !clinicHour.IsOpen)
        {
            ModelState.AddModelError(
                nameof(model.DayOfWeek),
                "The clinic is closed on this day " +
                "or working hours have not been configured.");

            return;
        }

        if (model.StartTime < clinicHour.OpeningTime ||
            model.EndTime > clinicHour.ClosingTime)
        {
            ModelState.AddModelError(
                string.Empty,
                $"Availability must be within clinic working hours " +
                $"({clinicHour.OpeningTime:HH:mm} - " +
                $"{clinicHour.ClosingTime:HH:mm}).");

            return;
        }

        var query = _context.Availabilities
            .AsNoTracking()
            .Where(a =>
                a.VeterinarianId == model.VeterinarianId &&
                a.DayOfWeek == model.DayOfWeek &&
                a.IsActive);

        if (excludedId.HasValue)
        {
            query = query.Where(a => a.Id != excludedId.Value);
        }

        var existingAvailabilities = await query.ToListAsync();

        var hasOverlap = existingAvailabilities.Any(a =>
            a.StartTime < model.EndTime &&
            a.EndTime > model.StartTime);

        if (hasOverlap)
        {
            ModelState.AddModelError(
                string.Empty,
                "This availability overlaps with an existing " +
                "active availability.");
        }
    }
}