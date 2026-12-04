using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Constants;
using VetCare.Data;
using VetCare.Models;
using VetCare.Services.Interfaces;

namespace VetCare.Controllers;

[Authorize(Roles = RoleNames.PetOwner)]
public class PetOwnerVaccinationsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IVaccinationService _vaccinationService;

    public PetOwnerVaccinationsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IVaccinationService vaccinationService)
    {
        _context = context;
        _userManager = userManager;
        _vaccinationService = vaccinationService;
    }

    // VACCINATION HISTORY
    [HttpGet]
    public async Task<IActionResult> Index(int? petId)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var result = await _vaccinationService
            .GetScheduleAsync(ownerId, petId);

        if (!result.Success)
            return NotFound();

        var pets = await _context.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .ToListAsync();

        ViewBag.Pets = pets;
        ViewBag.SelectedPetId = petId;

        return View(result);
    }

    // VACCINATION DETAILS
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var vaccination = await _vaccinationService
            .GetVaccinationAsync(ownerId, id);

        if (vaccination == null)
            return NotFound();

        return View(vaccination);
    }
}