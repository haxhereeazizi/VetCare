using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Constants;
using VetCare.Data;
using VetCare.Models;
using VetCare.Services.Interfaces;

namespace VetCare.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class AdminAppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAppointmentService _appointmentService;

    public AdminAppointmentsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IAppointmentService appointmentService)
    {
        _context = context;
        _userManager = userManager;
        _appointmentService = appointmentService;
    }

    // LIST APPOINTMENTS
    [HttpGet]
    public async Task<IActionResult> Index(
        AppointmentStatus? status)
    {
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
            .AsQueryable();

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
        var appointment = await _context.Appointments
            .AsNoTracking()
            .Include(a => a.Pet)
                .ThenInclude(p => p.Owner)
            .Include(a => a.Service)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v.User)
            .Include(a => a.MedicalRecord)
            .FirstOrDefaultAsync(a => a.Id == id);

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

        var exists = await _context.Appointments
            .AnyAsync(a => a.Id == id);

        if (!exists)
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

        var exists = await _context.Appointments
            .AnyAsync(a => a.Id == id);

        if (!exists)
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
}