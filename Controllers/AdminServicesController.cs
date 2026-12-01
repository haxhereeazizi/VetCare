using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Constants;
using VetCare.Data;
using VetCare.Models;
using VetCare.ViewModels;

namespace VetCare.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class AdminServicesController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminServicesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var services = await _context.Services.AsNoTracking()
            .OrderBy(s => s.Name).ToListAsync();
        return View(services);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new ServiceViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var name = model.Name.Trim();
        var exists = await _context.Services
            .AnyAsync(s => s.Name.ToLower() == name.ToLower());
        if (exists)
        {
            ModelState.AddModelError(nameof(model.Name),
                "A service with this name already exists.");
            return View(model);
        }

        var service = new Service
        {
            Name = name,
            Description = model.Description?.Trim(),
            Price = model.Price,
            DurationInMinutes = model.DurationInMinutes,
            IsActive = model.IsActive
        };
        _context.Services.Add(service);
        try
        {
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Service created successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty,
                "An error occurred while creating the service.");
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var service = await _context.Services.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);
        if (service == null) return NotFound();

        var model = new ServiceViewModel
        {
            Id = service.Id,
            Name = service.Name,
            Description = service.Description,
            Price = service.Price,
            DurationInMinutes = service.DurationInMinutes,
            IsActive = service.IsActive
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var service = await _context.Services
            .FirstOrDefaultAsync(s => s.Id == id);
        if (service == null) return NotFound();

        var name = model.Name.Trim();
        var exists = await _context.Services.AnyAsync(s => s.Id != id &&
            s.Name.ToLower() == name.ToLower());
        if (exists)
        {
            ModelState.AddModelError(nameof(model.Name),
                "A service with this name already exists.");
            return View(model);
        }

        // Protect existing pending and approved appointments.
        if (service.IsActive && !model.IsActive)
        {
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
            var clinicNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone);

            var hasActiveAppointments = await _context.Appointments
                .AnyAsync(a => a.ServiceId == id && a.EndTime > clinicNow &&
                    (a.Status == AppointmentStatus.Pending ||
                     a.Status == AppointmentStatus.Approved));

            if (hasActiveAppointments)
            {
                ModelState.AddModelError(string.Empty,
                    "This service cannot be deactivated because existing appointments would be affected.");
                return View(model);
            }
        }

        service.Name = name;
        service.Description = model.Description?.Trim();
        service.Price = model.Price;
        service.DurationInMinutes = model.DurationInMinutes;
        service.IsActive = model.IsActive;

        try
        {
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["SuccessMessage"] = "Service updated successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            ModelState.AddModelError(string.Empty,
                "An error occurred while updating the service.");
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var service = await _context.Services.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id);
        if (service == null) return NotFound();
        return View(service);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();
        var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == id);
        if (service == null) return NotFound();

        var hasAppointments = await _context.Appointments.AnyAsync(a => a.ServiceId == id);
        if (hasAppointments)
        {
            TempData["ErrorMessage"] = "This service cannot be deleted because "
                + "associated appointments exist. You can deactivate it instead when no active appointments remain.";
            return RedirectToAction(nameof(Index));
        }

        var isAssigned = await _context.VeterinarianServices.AnyAsync(vs => vs.ServiceId == id);
        if (isAssigned)
        {
            TempData["ErrorMessage"] = "This service is assigned to veterinarians. "
                + "Remove the assignments before deleting it.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            _context.Services.Remove(service);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["SuccessMessage"] = "Service deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            TempData["ErrorMessage"] = "An error occurred while deleting the service.";
            return RedirectToAction(nameof(Index));
        }
    }
}
