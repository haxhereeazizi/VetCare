using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Constants;
using VetCare.Data;
using VetCare.Models;
using VetCare.Services.Interfaces;
using VetCare.ViewModels;

namespace VetCare.Controllers;

[Authorize(Roles = RoleNames.Veterinarian)]
public class VeterinarianAppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAppointmentService _appointmentService;

    public VeterinarianAppointmentsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IAppointmentService appointmentService)
    {
        _context = context;
        _userManager = userManager;
        _appointmentService = appointmentService;
    }

    // LIST OWN APPOINTMENTS
    [HttpGet]
    public async Task<IActionResult> Index(
        AppointmentStatus? status)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
            return Challenge();

        if (!ModelState.IsValid ||
            (status.HasValue && !Enum.IsDefined(status.Value)))
        {
            return BadRequest();
        }

        var query = _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
                .ThenInclude(p => p.Owner)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v.User)
            .Where(a => a.Veterinarian.UserId == userId);

        if (status.HasValue)
        {
            query = query.Where(a =>
                a.Status == status.Value);
        }

        var appointments = await query
            .OrderByDescending(a => a.StartTime)
            .ToListAsync();

        ViewBag.SelectedStatus = status;

        return View(appointments);
    }

    // APPOINTMENT DETAILS
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
            return Challenge();

        var appointment = await FindOwnedAppointmentAsync(
            id, userId);

        if (appointment == null)
            return NotFound();

        return View(appointment);
    }

    // APPROVE APPOINTMENT
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
            return Challenge();

        var appointment = await FindOwnedAppointmentAsync(
            id, userId);

        if (appointment == null)
            return NotFound();

        var result = await _appointmentService
            .ApproveAsync(userId, id);

        if (result.Success)
            TempData["SuccessMessage"] = result.Message;
        else
            TempData["ErrorMessage"] = result.Message;

        return RedirectToAction(
            nameof(Details),
            new { id });
    }

    // REJECT APPOINTMENT
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id)
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
            return Challenge();

        var appointment = await FindOwnedAppointmentAsync(
            id, userId);

        if (appointment == null)
            return NotFound();

        var result = await _appointmentService
            .RejectAsync(userId, id);

        if (result.Success)
            TempData["SuccessMessage"] = result.Message;
        else
            TempData["ErrorMessage"] = result.Message;

        return RedirectToAction(
            nameof(Details),
            new { id });
    }

    // COMPLETE APPOINTMENT - GET
[HttpGet]
public async Task<IActionResult> Complete(int id)
{
    var userId = _userManager.GetUserId(User);

    if (userId == null)
        return Challenge();

    var appointment = await FindOwnedAppointmentAsync(
        id, userId);

    if (appointment == null)
        return NotFound();

    if (appointment.Status != AppointmentStatus.Approved)
    {
        TempData["ErrorMessage"] =
            "Only approved appointments can be completed.";

        return RedirectToAction(nameof(Details), new { id });
    }

    if (appointment.EndTime > GetClinicNow())
    {
        TempData["ErrorMessage"] =
            "The appointment has not ended yet.";

        return RedirectToAction(nameof(Details), new { id });
    }

    if (appointment.MedicalRecord != null)
    {
        TempData["ErrorMessage"] =
            "A medical record already exists.";

        return RedirectToAction(nameof(Details), new { id });
    }

    var model = new MedicalRecordViewModel();

    PopulateMedicalRecordInformation(model, appointment);

    return View(model);
}

// COMPLETE APPOINTMENT - POST
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Complete(
    int id, MedicalRecordViewModel model)
{
    if (id != model.AppointmentId)
        return BadRequest();

    var userId = _userManager.GetUserId(User);

    if (userId == null)
        return Challenge();

    var appointment = await FindOwnedAppointmentAsync(
        id, userId);

    if (appointment == null)
        return NotFound();

    PopulateMedicalRecordInformation(model, appointment);

    if (!ModelState.IsValid)
        return View(model);

    var result = await _appointmentService
        .CompleteAsync(userId, id, model);

    if (!result.Success)
    {
        ModelState.AddModelError(
            string.Empty, result.Message);

        return View(model);
    }

    TempData["SuccessMessage"] = result.Message;

    return RedirectToAction(nameof(Details), new { id });
}
// EDIT MEDICAL RECORD - GET
[HttpGet]
public async Task<IActionResult> EditMedicalRecord(int id)
{
    var userId = _userManager.GetUserId(User);

    if (userId == null)
        return Challenge();

    var appointment = await FindOwnedAppointmentAsync(
        id, userId);

    if (appointment == null)
        return NotFound();

    if (appointment.Status != AppointmentStatus.Completed ||
        appointment.MedicalRecord == null)
    {
        TempData["ErrorMessage"] =
            "No editable medical record is available.";

        return RedirectToAction(nameof(Details), new { id });
    }

    var model = new MedicalRecordViewModel
    {
        Diagnosis = appointment.MedicalRecord.Diagnosis,
        Treatment = appointment.MedicalRecord.Treatment,
        Notes = appointment.MedicalRecord.Notes
    };

    PopulateMedicalRecordInformation(model, appointment);

    return View(model);
}

// EDIT MEDICAL RECORD - POST
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> EditMedicalRecord(
    int id, MedicalRecordViewModel model)
{
    if (id != model.AppointmentId)
        return BadRequest();

    var userId = _userManager.GetUserId(User);

    if (userId == null)
        return Challenge();

    var appointment = await FindOwnedAppointmentAsync(
        id, userId);

    if (appointment == null)
        return NotFound();

    PopulateMedicalRecordInformation(model, appointment);

    if (!ModelState.IsValid)
        return View(model);

    var result = await _appointmentService
        .UpdateMedicalRecordAsync(userId, id, model);

    if (!result.Success)
    {
        ModelState.AddModelError(
            string.Empty, result.Message);

        return View(model);
    }

    TempData["SuccessMessage"] = result.Message;

    return RedirectToAction(nameof(Details), new { id });
}
// POPULATE DISPLAY INFORMATION
private static void PopulateMedicalRecordInformation(
    MedicalRecordViewModel model,
    Appointment appointment)
{
    model.AppointmentId = appointment.Id;
    model.PetName = appointment.Pet.Name;
    model.ServiceName = appointment.Service.Name;
    model.AppointmentStartTime = appointment.StartTime;
    model.AppointmentEndTime = appointment.EndTime;
}

// CLINIC LOCAL TIME
private static DateTime GetClinicNow()
{
    var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
        "Europe/Istanbul");

    return TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.UtcNow, timeZone);
}
    // OWNERSHIP VALIDATION
    private async Task<Appointment?> FindOwnedAppointmentAsync(
        int id, string userId)
    {
        return await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
                .ThenInclude(p => p.Owner)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v.User)
            .Include(a => a.MedicalRecord)
            .FirstOrDefaultAsync(a =>
                a.Id == id &&
                a.Veterinarian.UserId == userId);
    }
}