using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Constants;
using VetCare.Data;
using VetCare.DTOs;
using VetCare.Models;
using VetCare.Services.Interfaces;
using Microsoft.AspNetCore.Antiforgery;

namespace VetCare.Controllers.Api;

[ApiController]
[Route("api/appointments")]
[Authorize(Roles = RoleNames.PetOwner)]
public class AppointmentsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    private readonly UserManager<ApplicationUser> _userManager;

    private readonly IAvailabilityService _availabilityService;
    private readonly IAppointmentService _appointmentService;

    public AppointmentsController(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    IAvailabilityService availabilityService,
    IAppointmentService appointmentService)
{
    _context = context;
    _userManager = userManager;
    _availabilityService = availabilityService;
    _appointmentService = appointmentService;
}

    // GET: api/appointments/available-slots
    [AllowAnonymous]
    [HttpGet("available-slots")]
    public async Task<ActionResult<AvailableSlotsResult>>
        GetAvailableSlots(
            [FromQuery] int veterinarianId,
            [FromQuery] int serviceId,
            [FromQuery] DateTime? date)
    {
        if (!date.HasValue)
        {
            return BadRequest(new
            {
                message = "Appointment date is required."
            });
        }

        var result = await _availabilityService
            .GetAvailableSlotsAsync(
                veterinarianId,
                serviceId,
                date.Value);

        if (!result.Success)
        {
            if (result.Message == "Veterinarian not found." ||
                result.Message == "Active service not found.")
            {
                return NotFound(result);
            }

            return BadRequest(result);
        }

        return Ok(result);
    }
    // POST: api/appointments
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<ActionResult<AppointmentDto>>
    CreateAppointment(
        [FromBody] AppointmentRequest request)
{
    var ownerId = _userManager.GetUserId(User);

    if (ownerId == null)
    {
        return Unauthorized();
    }

    var result = await _appointmentService.CreateAsync(
        ownerId,
        request);

    if (!result.Success)
    {
        return BadRequest(new
        {
            message = result.Message
        });
    }

    if (!result.AppointmentId.HasValue)
    {
        return Problem(
            "The appointment ID could not be retrieved.");
    }

    var appointmentId = result.AppointmentId.Value;

    var query = _context.Appointments
        .AsNoTracking()
        .Where(a =>
            a.Id == appointmentId &&
            a.Pet.OwnerId == ownerId);

    var appointment = await ProjectAppointments(query)
        .FirstOrDefaultAsync();

    if (appointment == null)
    {
        return Problem(
            "The created appointment could not be retrieved.");
    }

    return CreatedAtAction(
        nameof(GetAppointment),
        new { id = appointment.Id },
        appointment);
}
    // GET: api/appointments
    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>>
        GetAppointments(
            [FromQuery] int? petId,
            [FromQuery] AppointmentStatus? status,
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
        {
            return Unauthorized();
        }

        if (status.HasValue &&
            !Enum.IsDefined(status.Value))
        {
            return BadRequest(new
            {
                message = "Invalid appointment status."
            });
        }

        if (fromDate.HasValue &&
            toDate.HasValue &&
            fromDate.Value.Date > toDate.Value.Date)
        {
            return BadRequest(new
            {
                message = "Invalid date range."
            });
        }

        var query = _context.Appointments
            .AsNoTracking()
            .Where(a => a.Pet.OwnerId == ownerId);

        if (petId.HasValue)
        {
            var ownsPet = await _context.Pets
                .AnyAsync(p =>
                    p.Id == petId.Value &&
                    p.OwnerId == ownerId);

            if (!ownsPet)
            {
                return NotFound(new
                {
                    message = "Pet not found."
                });
            }

            query = query.Where(a =>
                a.PetId == petId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(a =>
                a.Status == status.Value);
        }

        if (fromDate.HasValue)
        {
            var startDate = fromDate.Value.Date;

            query = query.Where(a =>
                a.StartTime >= startDate);
        }

        if (toDate.HasValue)
        {
            if (toDate.Value.Date == DateTime.MaxValue.Date)
            {
                return BadRequest(new
                {
                    message = "Invalid end date."
                });
            }

            var endDate = toDate.Value.Date.AddDays(1);

            query = query.Where(a =>
                a.StartTime < endDate);
        }

        var appointments = await ProjectAppointments(
            query.OrderByDescending(a => a.StartTime))
            .ToListAsync();

        return Ok(appointments);
    }

    // GET: api/appointments/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppointmentDto>>
        GetAppointment(int id)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
        {
            return Unauthorized();
        }

        var query = _context.Appointments
            .AsNoTracking()
            .Where(a =>
                a.Id == id &&
                a.Pet.OwnerId == ownerId);

        var appointment = await ProjectAppointments(query)
            .FirstOrDefaultAsync();

        if (appointment == null)
        {
            return NotFound(new
            {
                message = "Appointment not found."
            });
        }

        return Ok(appointment);
    }

    // GET: api/appointments/csrf-token
[HttpGet("csrf-token")]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public IActionResult GetCsrfToken(
    [FromServices] IAntiforgery antiforgery)
{
    var tokens = antiforgery.GetAndStoreTokens(HttpContext);

    return Ok(new
    {
        token = tokens.RequestToken,
        headerName = tokens.HeaderName
    });
}

    private static IQueryable<AppointmentDto>
        ProjectAppointments(IQueryable<Appointment> query)
    {
        return query.Select(a => new AppointmentDto
        {
            Id = a.Id,

            PetId = a.PetId,
            PetName = a.Pet.Name,

            VeterinarianId = a.VeterinarianId,

            VeterinarianName =
                a.Veterinarian.User.FirstName + " " +
                a.Veterinarian.User.LastName,

            ServiceId = a.ServiceId,
            ServiceName = a.Service.Name,

            StartTime = a.StartTime,
            EndTime = a.EndTime,

            Price = a.Price,
            DurationInMinutes = a.DurationInMinutes,

            Status = a.Status.ToString(),

            Notes = a.Notes,
            CreatedAt = a.CreatedAt
        });
    }
}