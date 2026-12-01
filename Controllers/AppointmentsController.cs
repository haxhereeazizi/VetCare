using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetCare.Constants;
using VetCare.Data;
using VetCare.Models;
using VetCare.Services.Interfaces;
using VetCare.ViewModels;

namespace VetCare.Controllers;

[Authorize(Roles = RoleNames.PetOwner)]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAppointmentService _appointmentService;

    public AppointmentsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IAppointmentService appointmentService)
    {
        _context = context;
        _userManager = userManager;
        _appointmentService = appointmentService;
    }

    // READ - List appointments
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var appointments = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v.User)
            .Where(a => a.Pet.OwnerId == ownerId)
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();

        return View(appointments);
    }

    // READ - Appointment details
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var appointment =
            await FindOwnedAppointmentAsync(id, ownerId);

        if (appointment == null)
            return NotFound();

        return View(appointment);
    }

    // CREATE - Display form
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var model = new AppointmentViewModel
        {
            AppointmentDate = GetClinicNow().Date.AddDays(1)
        };

        await LoadDropdownsAsync(model, ownerId);

        return View(model);
    }

    // CREATE - Save appointment
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        AppointmentViewModel model)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(model, ownerId);
            return View(model);
        }

        var result = await _appointmentService.CreateAsync(
            ownerId,
            model);

        if (!result.Success)
        {
            ModelState.AddModelError(
                string.Empty,
                result.Message);

            await LoadDropdownsAsync(model, ownerId);

            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;

        return RedirectToAction(nameof(Index));
    }

    // UPDATE - Display form
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var appointment =
            await FindOwnedAppointmentAsync(id, ownerId);

        if (appointment == null)
            return NotFound();

        if (appointment.Status != AppointmentStatus.Pending ||
            appointment.StartTime <= GetClinicNow())
        {
            TempData["ErrorMessage"] =
                "Only future pending appointments can be edited.";

            return RedirectToAction(nameof(Index));
        }

        var model = new AppointmentViewModel
        {
            Id = appointment.Id,
            PetId = appointment.PetId,
            ServiceId = appointment.ServiceId,
            VeterinarianId = appointment.VeterinarianId,
            AppointmentDate = appointment.StartTime.Date,
            StartTime = TimeOnly.FromDateTime(
                appointment.StartTime),
            Notes = appointment.Notes
        };

        await LoadDropdownsAsync(model, ownerId);

        return View(model);
    }

    // UPDATE - Save changes
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        AppointmentViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var appointment =
            await FindOwnedAppointmentAsync(id, ownerId);

        if (appointment == null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(model, ownerId);
            return View(model);
        }

        var result = await _appointmentService.UpdateAsync(
            ownerId,
            id,
            model);

        if (!result.Success)
        {
            ModelState.AddModelError(
                string.Empty,
                result.Message);

            await LoadDropdownsAsync(model, ownerId);

            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;

        return RedirectToAction(nameof(Index));
    }

    // CANCEL - Display confirmation
    [HttpGet]
    public async Task<IActionResult> Cancel(int id)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var appointment =
            await FindOwnedAppointmentAsync(id, ownerId);

        if (appointment == null)
            return NotFound();

        if ((appointment.Status != AppointmentStatus.Pending &&
             appointment.Status != AppointmentStatus.Approved) ||
            appointment.StartTime <= GetClinicNow())
        {
            TempData["ErrorMessage"] =
                "This appointment cannot be cancelled.";

            return RedirectToAction(nameof(Index));
        }

        return View(appointment);
    }

    // CANCEL - Confirm cancellation
    [HttpPost, ActionName("Cancel")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelConfirmed(int id)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var appointment =
            await FindOwnedAppointmentAsync(id, ownerId);

        if (appointment == null)
            return NotFound();

        var result = await _appointmentService.CancelAsync(
            ownerId,
            id);

        if (result.Success)
            TempData["SuccessMessage"] = result.Message;
        else
            TempData["ErrorMessage"] = result.Message;

        return RedirectToAction(nameof(Index));
    }

    // DELETE - Display confirmation
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var appointment =
            await FindOwnedAppointmentAsync(id, ownerId);

        if (appointment == null)
            return NotFound();

        if (appointment.Status != AppointmentStatus.Pending ||
            appointment.StartTime <= GetClinicNow())
        {
            TempData["ErrorMessage"] =
                "Only future pending appointments can be deleted.";

            return RedirectToAction(nameof(Index));
        }

        return View(appointment);
    }

    // DELETE - Confirm deletion
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var appointment =
            await FindOwnedAppointmentAsync(id, ownerId);

        if (appointment == null)
            return NotFound();

        var result = await _appointmentService.DeleteAsync(
            ownerId,
            id);

        if (result.Success)
            TempData["SuccessMessage"] = result.Message;
        else
            TempData["ErrorMessage"] = result.Message;

        return RedirectToAction(nameof(Index));
    }

    // AJAX - Get veterinarians providing selected service
    [HttpGet]
    public async Task<IActionResult> GetVeterinarians(
        int serviceId)
    {
        if (serviceId <= 0)
            return BadRequest();

        var veterinarians = await _context.VeterinarianServices
            .AsNoTracking()
            .Where(vs =>
                vs.ServiceId == serviceId &&
                vs.Service.IsActive)
            .OrderBy(vs => vs.Veterinarian.User.FirstName)
            .ThenBy(vs => vs.Veterinarian.User.LastName)
            .Select(vs => new
            {
                id = vs.VeterinarianId,
                name = vs.Veterinarian.User.FirstName + " " +
                       vs.Veterinarian.User.LastName,
                specialization = vs.Veterinarian.Specialization
            })
            .ToListAsync();

        return Json(veterinarians);
    }

    // AJAX - Get service price and duration
    [HttpGet]
    public async Task<IActionResult> GetServiceDetails(
        int serviceId)
    {
        var service = await _context.Services
            .AsNoTracking()
            .Where(s =>
                s.Id == serviceId &&
                s.IsActive)
            .Select(s => new
            {
                id = s.Id,
                name = s.Name,
                price = s.Price,
                durationInMinutes = s.DurationInMinutes
            })
            .FirstOrDefaultAsync();

        if (service == null)
            return NotFound();

        return Json(service);
    }

    // HELPER - Find appointment with ownership validation
    private async Task<Appointment?> FindOwnedAppointmentAsync(
        int id,
        string ownerId)
    {
        return await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v.User)
            .FirstOrDefaultAsync(a =>
                a.Id == id &&
                a.Pet.OwnerId == ownerId);
    }

    // HELPER - Populate dropdown lists
    private async Task LoadDropdownsAsync(
        AppointmentViewModel model,
        string ownerId)
    {
        model.Pets = await _context.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = p.Name + " - " + p.Species
            })
            .ToListAsync();

        model.Services = await _context.Services
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new SelectListItem
            {
                Value = s.Id.ToString(),
                Text = s.Name
            })
            .ToListAsync();

        model.Veterinarians =
            await _context.VeterinarianServices
                .AsNoTracking()
                .Where(vs =>
                    vs.ServiceId == model.ServiceId &&
                    vs.Service.IsActive)
                .OrderBy(vs => vs.Veterinarian.User.FirstName)
                .ThenBy(vs => vs.Veterinarian.User.LastName)
                .Select(vs => new SelectListItem
                {
                    Value = vs.VeterinarianId.ToString(),
                    Text =
                        vs.Veterinarian.User.FirstName + " " +
                        vs.Veterinarian.User.LastName + " - " +
                        vs.Veterinarian.Specialization
                })
                .ToListAsync();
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