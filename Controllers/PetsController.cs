using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Constants;
using VetCare.Data;
using VetCare.Models;
using VetCare.ViewModels;

namespace VetCare.Controllers;

[Authorize(Roles = RoleNames.PetOwner)]
public class PetsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PetsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // READ - List pets
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var pets = await _context.Pets
            .AsNoTracking()
            .Where(p => p.OwnerId == ownerId)
            .OrderBy(p => p.Name)
            .ToListAsync();

        return View(pets);
    }

    // READ - Pet details
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var pet = await _context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p =>
                p.Id == id && p.OwnerId == ownerId);

        if (pet == null)
            return NotFound();

        return View(pet);
    }

    // CREATE - Display form
    [HttpGet]
    public IActionResult Create()
    {
        return View(new PetViewModel());
    }

    // CREATE - Save pet
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        PetViewModel model)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        if (!ModelState.IsValid)
            return View(model);

        var pet = new Pet
        {
            Name = model.Name.Trim(),
            Species = model.Species.Trim(),
            Breed = model.Breed.Trim(),
            BirthDate = model.BirthDate,
            Weight = model.Weight,
            Gender = model.Gender,
            OwnerId = ownerId
        };

        try
        {
            _context.Pets.Add(pet);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Pet added successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "An error occurred while adding the pet.");

            return View(model);
        }
    }

    // UPDATE - Display form
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var pet = await _context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p =>
                p.Id == id && p.OwnerId == ownerId);

        if (pet == null)
            return NotFound();

        var model = new PetViewModel
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            Weight = pet.Weight,
            Gender = pet.Gender ?? "Unknown"
        };

        return View(model);
    }

    // UPDATE - Save changes
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        PetViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var pet = await _context.Pets
            .FirstOrDefaultAsync(p =>
                p.Id == id && p.OwnerId == ownerId);

        if (pet == null)
            return NotFound();

        if (!ModelState.IsValid)
            return View(model);

        pet.Name = model.Name.Trim();
        pet.Species = model.Species.Trim();
        pet.Breed = model.Breed.Trim();
        pet.BirthDate = model.BirthDate;
        pet.Weight = model.Weight;
        pet.Gender = model.Gender;

        try
        {
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Pet updated successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "An error occurred while updating the pet.");

            return View(model);
        }
    }

    // DELETE - Display confirmation
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        var pet = await _context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p =>
                p.Id == id && p.OwnerId == ownerId);

        if (pet == null)
            return NotFound();

        return View(pet);
    }

    // DELETE - Confirm deletion
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
            return Challenge();

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var pet = await _context.Pets
            .FirstOrDefaultAsync(p =>
                p.Id == id && p.OwnerId == ownerId);

        if (pet == null)
            return NotFound();

        var hasAppointments = await _context.Appointments
            .AnyAsync(a => a.PetId == id);

        var hasVaccinations = await _context.Vaccinations
            .AnyAsync(v => v.PetId == id);

        if (hasAppointments || hasVaccinations)
        {
            TempData["ErrorMessage"] =
                "This pet cannot be deleted because it has " +
                "appointment or vaccination records.";

            return RedirectToAction(nameof(Index));
        }

        try
        {
            _context.Pets.Remove(pet);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                "Pet deleted successfully.";
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            TempData["ErrorMessage"] =
                "An error occurred while deleting the pet.";
        }

        return RedirectToAction(nameof(Index));
    }
}