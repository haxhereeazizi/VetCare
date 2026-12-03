using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Constants;
using VetCare.Data;
using VetCare.Models;

namespace VetCare.Controllers;

[Authorize(Roles = RoleNames.PetOwner)]
public class PetOwnerVaccinationsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PetOwnerVaccinationsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // VACCINATION HISTORY
    [HttpGet]
    public async Task<IActionResult> Index(int? petId)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var pets = await _context.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .ToListAsync();

        if (petId.HasValue &&
            !pets.Any(p => p.Id == petId.Value))
        {
            return NotFound();
        }

        var query = _context.Vaccinations
            .AsNoTracking()
            .Include(v => v.Pet)
            .Include(v => v.Veterinarian)
                .ThenInclude(v => v.User)
            .Where(v => v.Pet.OwnerId == ownerId);

        if (petId.HasValue)
        {
            query = query.Where(v =>
                v.PetId == petId.Value);
        }

        var vaccinations = await query
            .OrderByDescending(v => v.VaccinationDate)
            .ThenByDescending(v => v.Id)
            .ToListAsync();

        ViewBag.Pets = pets;
        ViewBag.SelectedPetId = petId;

        return View(vaccinations);
    }

    // VACCINATION DETAILS
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var vaccination = await _context.Vaccinations
            .AsNoTracking()
            .Include(v => v.Pet)
            .Include(v => v.Veterinarian)
                .ThenInclude(v => v.User)
            .FirstOrDefaultAsync(v =>
                v.Id == id &&
                v.Pet.OwnerId == ownerId);

        if (vaccination == null)
            return NotFound();

        return View(vaccination);
    }
}