using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetCare.Constants;
using VetCare.Data;
using VetCare.Models;
using VetCare.ViewModels;

namespace VetCare.Controllers;

[Authorize(Roles = RoleNames.Veterinarian)]
public class VeterinarianVaccinationsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinarianVaccinationsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // LIST VACCINATIONS
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var veterinarianId = await GetVeterinarianIdAsync();

        if (veterinarianId == null)
            return Forbid();

        var vaccinations = await _context.Vaccinations
            .AsNoTracking()
            .Include(v => v.Pet)
                .ThenInclude(p => p.Owner)
            .Where(v => v.VeterinarianId == veterinarianId.Value)
            .OrderByDescending(v => v.VaccinationDate)
            .ThenByDescending(v => v.Id)
            .ToListAsync();

        return View(vaccinations);
    }

    // VACCINATION DETAILS
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var veterinarianId = await GetVeterinarianIdAsync();

        if (veterinarianId == null)
            return Forbid();

        var vaccination = await FindOwnedVaccinationAsync(
            id, veterinarianId.Value);

        if (vaccination == null)
            return NotFound();

        return View(vaccination);
    }

    // CREATE VACCINATION - GET
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var veterinarianId = await GetVeterinarianIdAsync();

        if (veterinarianId == null)
            return Forbid();

        var model = new VaccinationViewModel
        {
            VaccinationDate = GetClinicToday()
        };

        await LoadPetsAsync(model, veterinarianId.Value);

        return View(model);
    }

    // CREATE VACCINATION - POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        VaccinationViewModel model)
    {
        var veterinarianId = await GetVeterinarianIdAsync();

        if (veterinarianId == null)
            return Forbid();

        await ValidatePetAsync(model, veterinarianId.Value);

        if (!ModelState.IsValid)
        {
            await LoadPetsAsync(model, veterinarianId.Value);
            return View(model);
        }

        var vaccination = new Vaccination
        {
            PetId = model.PetId,
            VeterinarianId = veterinarianId.Value,
            VaccineName = model.VaccineName.Trim(),
            VaccinationDate = model.VaccinationDate!.Value.Date,
            NextVaccinationDate = model.NextVaccinationDate?.Date,
            Notes = model.Notes?.Trim()
        };

        _context.Vaccinations.Add(vaccination);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The vaccination record could not be saved.");

            await LoadPetsAsync(model, veterinarianId.Value);

            return View(model);
        }

        TempData["SuccessMessage"] =
            "Vaccination record created successfully.";

        return RedirectToAction(nameof(Index));
    }
    // EDIT VACCINATION - GET
[HttpGet]
public async Task<IActionResult> Edit(int id)
{
    var veterinarianId = await GetVeterinarianIdAsync();

    if (veterinarianId == null)
        return Forbid();

    var vaccination = await FindOwnedVaccinationAsync(
        id, veterinarianId.Value);

    if (vaccination == null)
        return NotFound();

    var model = new VaccinationViewModel
    {
        Id = vaccination.Id,
        PetId = vaccination.PetId,
        VaccineName = vaccination.VaccineName,
        VaccinationDate = vaccination.VaccinationDate,
        NextVaccinationDate = vaccination.NextVaccinationDate,
        Notes = vaccination.Notes
    };

    await LoadPetsAsync(model, veterinarianId.Value);

    return View(model);
}

// EDIT VACCINATION - POST
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Edit(
    int id, VaccinationViewModel model)
{
    if (id != model.Id)
        return BadRequest();

    var veterinarianId = await GetVeterinarianIdAsync();

    if (veterinarianId == null)
        return Forbid();

    var vaccination = await _context.Vaccinations
        .FirstOrDefaultAsync(v =>
            v.Id == id &&
            v.VeterinarianId == veterinarianId.Value);

    if (vaccination == null)
        return NotFound();

    // Prevent changing the pet of an existing record
    if (model.PetId != vaccination.PetId)
    {
        ModelState.AddModelError(
            nameof(model.PetId),
            "The pet of an existing vaccination record cannot be changed.");
    }

    await ValidatePetAsync(model, veterinarianId.Value);

    if (!ModelState.IsValid)
    {
        await LoadPetsAsync(model, veterinarianId.Value);
        return View(model);
    }

    vaccination.VaccineName = model.VaccineName.Trim();

    vaccination.VaccinationDate =
        model.VaccinationDate!.Value.Date;

    vaccination.NextVaccinationDate =
        model.NextVaccinationDate?.Date;

    vaccination.Notes = model.Notes?.Trim();

    try
    {
        await _context.SaveChangesAsync();
    }
    catch (DbUpdateException)
    {
        ModelState.AddModelError(
            string.Empty,
            "The vaccination record could not be updated.");

        await LoadPetsAsync(model, veterinarianId.Value);

        return View(model);
    }

    TempData["SuccessMessage"] =
        "Vaccination record updated successfully.";

    return RedirectToAction(nameof(Details), new { id });
}

// DELETE VACCINATION - GET
[HttpGet]
public async Task<IActionResult> Delete(int id)
{
    var veterinarianId = await GetVeterinarianIdAsync();

    if (veterinarianId == null)
        return Forbid();

    var vaccination = await FindOwnedVaccinationAsync(
        id, veterinarianId.Value);

    if (vaccination == null)
        return NotFound();

    return View(vaccination);
}

// DELETE VACCINATION - POST
[HttpPost, ActionName("Delete")]
[ValidateAntiForgeryToken]
public async Task<IActionResult> DeleteConfirmed(int id)
{
    var veterinarianId = await GetVeterinarianIdAsync();

    if (veterinarianId == null)
        return Forbid();

    var vaccination = await _context.Vaccinations
        .FirstOrDefaultAsync(v =>
            v.Id == id &&
            v.VeterinarianId == veterinarianId.Value);

    if (vaccination == null)
        return NotFound();

    _context.Vaccinations.Remove(vaccination);

    try
    {
        await _context.SaveChangesAsync();
    }
    catch (DbUpdateException)
    {
        TempData["ErrorMessage"] =
            "The vaccination record could not be deleted.";

        return RedirectToAction(nameof(Details), new { id });
    }

    TempData["SuccessMessage"] =
        "Vaccination record deleted successfully.";

    return RedirectToAction(nameof(Index));
}
    // GET CURRENT VETERINARIAN
    private async Task<int?> GetVeterinarianIdAsync()
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
            return null;

        return await _context.Veterinarians
            .AsNoTracking()
            .Where(v => v.UserId == userId)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync();
    }

    // OWNERSHIP VALIDATION
    private async Task<Vaccination?> FindOwnedVaccinationAsync(
        int id, int veterinarianId)
    {
        return await _context.Vaccinations
            .AsNoTracking()
            .Include(v => v.Pet)
                .ThenInclude(p => p.Owner)
            .Include(v => v.Veterinarian)
                .ThenInclude(v => v.User)
            .FirstOrDefaultAsync(v =>
                v.Id == id &&
                v.VeterinarianId == veterinarianId);
    }

    // LOAD ELIGIBLE PETS
    private async Task LoadPetsAsync(
        VaccinationViewModel model,
        int veterinarianId)
    {
        model.Pets = await _context.Pets
            .AsNoTracking()
            .Where(p => p.Appointments.Any(a =>
                a.VeterinarianId == veterinarianId &&
                a.Status == AppointmentStatus.Completed))
            .OrderBy(p => p.Name)
            .Select(p => new SelectListItem
            {
                Value = p.Id.ToString(),
                Text = p.Name + " - " + p.Species +
                       " (" + p.Owner.FirstName + " " +
                       p.Owner.LastName + ")"
            })
            .ToListAsync();
    }

    // VALIDATE PET ELIGIBILITY
    private async Task ValidatePetAsync(
        VaccinationViewModel model,
        int veterinarianId)
    {
        var pet = await _context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p =>
                p.Id == model.PetId &&
                p.Appointments.Any(a =>
                    a.VeterinarianId == veterinarianId &&
                    a.Status == AppointmentStatus.Completed));

        if (pet == null)
        {
            ModelState.AddModelError(
                nameof(model.PetId),
                "The selected pet is not available to you.");

            return;
        }

        if (pet.BirthDate.HasValue &&
            model.VaccinationDate.HasValue &&
            model.VaccinationDate.Value.Date <
                pet.BirthDate.Value.Date)
        {
            ModelState.AddModelError(
                nameof(model.VaccinationDate),
                "Vaccination date cannot be before the pet's birth date.");
        }
    }

    // CLINIC LOCAL DATE
    private static DateTime GetClinicToday()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            "Europe/Istanbul");

        return TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow, timeZone).Date;
    }
}