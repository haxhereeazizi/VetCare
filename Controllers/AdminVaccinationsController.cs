using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Constants;
using VetCare.Data;

namespace VetCare.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class AdminVaccinationsController : Controller
{
    private readonly ApplicationDbContext _context;

    public AdminVaccinationsController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    // ALL VACCINATION RECORDS
    [HttpGet]
    public async Task<IActionResult> Index(
        int? veterinarianId,
        string? search,
        string? status)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            "Europe/Istanbul");

        var today = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow, timeZone).Date;

        var upcomingLimit = today.AddDays(30);

        var query = _context.Vaccinations
            .AsNoTracking()
            .Include(v => v.Pet)
                .ThenInclude(p => p.Owner)
            .Include(v => v.Veterinarian)
                .ThenInclude(v => v.User)
            .AsQueryable();

        // Veterinarian filter
        if (veterinarianId.HasValue)
        {
            query = query.Where(v =>
                v.VeterinarianId == veterinarianId.Value);
        }

        // Search filter
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();

            query = query.Where(v =>
                v.VaccineName.ToLower().Contains(term) ||
                v.Pet.Name.ToLower().Contains(term) ||
                v.Pet.Owner.FirstName.ToLower().Contains(term) ||
                v.Pet.Owner.LastName.ToLower().Contains(term));
        }

        // Schedule status filter
        switch (status)
        {
            case "overdue":
                query = query.Where(v =>
                    v.NextVaccinationDate.HasValue &&
                    v.NextVaccinationDate.Value < today);
                break;

            case "today":
                query = query.Where(v =>
                    v.NextVaccinationDate.HasValue &&
                    v.NextVaccinationDate.Value >= today &&
                    v.NextVaccinationDate.Value < today.AddDays(1));
                break;

            case "upcoming":
                query = query.Where(v =>
                    v.NextVaccinationDate.HasValue &&
                    v.NextVaccinationDate.Value >= today.AddDays(1) &&
                    v.NextVaccinationDate.Value < upcomingLimit.AddDays(1));
                break;

            case "scheduled":
                query = query.Where(v =>
                    v.NextVaccinationDate.HasValue &&
                    v.NextVaccinationDate.Value >= upcomingLimit.AddDays(1));
                break;

            case "not-scheduled":
                query = query.Where(v =>
                    !v.NextVaccinationDate.HasValue);
                break;

            case null:
            case "":
                break;

            default:
                return BadRequest();
        }

        var vaccinations = await query
            .OrderByDescending(v => v.VaccinationDate)
            .ThenByDescending(v => v.Id)
            .ToListAsync();

        ViewBag.Veterinarians = await _context.Veterinarians
            .AsNoTracking()
            .Include(v => v.User)
            .OrderBy(v => v.User.FirstName)
            .ThenBy(v => v.User.LastName)
            .ToListAsync();

        ViewBag.SelectedVeterinarianId = veterinarianId;
        ViewBag.Search = search;
        ViewBag.SelectedStatus = status;

        return View(vaccinations);
    }

    // VACCINATION DETAILS
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var vaccination = await _context.Vaccinations
            .AsNoTracking()
            .Include(v => v.Pet)
                .ThenInclude(p => p.Owner)
            .Include(v => v.Veterinarian)
                .ThenInclude(v => v.User)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vaccination == null)
            return NotFound();

        return View(vaccination);
    }
}