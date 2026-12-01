using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Constants;
using VetCare.Data;
using VetCare.Models;
using VetCare.ViewModels;

namespace VetCare.Controllers;

[Authorize(Roles = RoleNames.Admin)]
public class AdminVeterinariansController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminVeterinariansController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: AdminVeterinarians
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var veterinarians = await _context.Veterinarians
            .Include(v => v.User)
            .AsNoTracking()
            .OrderBy(v => v.User.FirstName)
            .ThenBy(v => v.User.LastName)
            .ToListAsync();

        return View(veterinarians);
    }

    // GET: AdminVeterinarians/Create
    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    // POST: AdminVeterinarians/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateVeterinarianViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();

        var existingUser = await _userManager
            .FindByEmailAsync(email);

        if (existingUser != null)
        {
            ModelState.AddModelError(
                nameof(model.Email),
                "This email address is already registered.");

            return View(model);
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var user = new ApplicationUser
            {
                FirstName = model.FirstName.Trim(),
                LastName = model.LastName.Trim(),
                Email = email,
                UserName = email,
                EmailConfirmed = true
            };

            var createResult = await _userManager
                .CreateAsync(user, model.Password);

            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty, error.Description);
                }

                await transaction.RollbackAsync();

                return View(model);
            }

            var roleResult = await _userManager
                .AddToRoleAsync(user, RoleNames.Veterinarian);

            if (!roleResult.Succeeded)
            {
                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty, error.Description);
                }

                await transaction.RollbackAsync();

                return View(model);
            }

            var veterinarian = new Veterinarian
            {
                UserId = user.Id,
                Specialization = model.Specialization.Trim(),
                Biography = model.Biography?.Trim()
            };

            _context.Veterinarians.Add(veterinarian);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            TempData["SuccessMessage"] =
                "Veterinarian created successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            ModelState.AddModelError(
                string.Empty,
                "An error occurred while creating the veterinarian.");

            return View(model);
        }
    }

    // GET: AdminVeterinarians/Edit/5
[HttpGet]
public async Task<IActionResult> Edit(int id)
{
    var veterinarian = await _context.Veterinarians
        .Include(v => v.User)
        .AsNoTracking()
        .FirstOrDefaultAsync(v => v.Id == id);

    if (veterinarian == null)
    {
        return NotFound();
    }

    var model = new EditVeterinarianViewModel
    {
        Id = veterinarian.Id,
        FirstName = veterinarian.User.FirstName,
        LastName = veterinarian.User.LastName,
        Specialization = veterinarian.Specialization,
        Biography = veterinarian.Biography
    };

    return View(model);
}

// POST: AdminVeterinarians/Edit/5
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Edit(
    int id, EditVeterinarianViewModel model)
{
    if (id != model.Id)
    {
        return BadRequest();
    }

    if (!ModelState.IsValid)
    {
        return View(model);
    }

    var veterinarian = await _context.Veterinarians
        .Include(v => v.User)
        .FirstOrDefaultAsync(v => v.Id == id);

    if (veterinarian == null)
    {
        return NotFound();
    }

    veterinarian.User.FirstName = model.FirstName.Trim();
    veterinarian.User.LastName = model.LastName.Trim();
    veterinarian.Specialization = model.Specialization.Trim();
    veterinarian.Biography = model.Biography?.Trim();

    try
    {
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] =
            "Veterinarian updated successfully.";

        return RedirectToAction(nameof(Index));
    }
    catch (DbUpdateException)
    {
        ModelState.AddModelError(
            string.Empty,
            "An error occurred while updating the veterinarian.");

        return View(model);
    }
}

// GET: AdminVeterinarians/Delete/5
[HttpGet]
public async Task<IActionResult> Delete(int id)
{
    var veterinarian = await _context.Veterinarians
        .Include(v => v.User)
        .AsNoTracking()
        .FirstOrDefaultAsync(v => v.Id == id);

    if (veterinarian == null)
    {
        return NotFound();
    }

    return View(veterinarian);
}

// POST: AdminVeterinarians/Delete/5
[HttpPost, ActionName("Delete")]
[ValidateAntiForgeryToken]
public async Task<IActionResult> DeleteConfirmed(int id)
{
    await using var transaction =
        await _context.Database.BeginTransactionAsync();

    var veterinarian = await _context.Veterinarians
        .Include(v => v.User)
        .FirstOrDefaultAsync(v => v.Id == id);

    if (veterinarian == null)
    {
        return NotFound();
    }

    var hasAppointments = await _context.Appointments
        .AnyAsync(a => a.VeterinarianId == id);

    var hasVaccinations = await _context.Vaccinations
        .AnyAsync(v => v.VeterinarianId == id);

    if (hasAppointments || hasVaccinations)
    {
        TempData["ErrorMessage"] =
            "This veterinarian cannot be deleted because "
            + "associated medical records or appointments exist.";

        return RedirectToAction(nameof(Index));
    }

    var user = veterinarian.User;

    if (!await _userManager.IsInRoleAsync(
            user, RoleNames.Veterinarian)
        || (await _userManager.GetRolesAsync(user)).Count != 1)
    {
        TempData["ErrorMessage"] =
            "This user account cannot be safely deleted.";

        return RedirectToAction(nameof(Index));
    }

    try
    {
        _context.Veterinarians.Remove(veterinarian);

        await _context.SaveChangesAsync();

        var deleteResult = await _userManager.DeleteAsync(user);

        if (!deleteResult.Succeeded)
        {
            await transaction.RollbackAsync();

            TempData["ErrorMessage"] =
                "The veterinarian account could not be deleted.";

            return RedirectToAction(nameof(Index));
        }

        await transaction.CommitAsync();

        TempData["SuccessMessage"] =
            "Veterinarian deleted successfully.";

        return RedirectToAction(nameof(Index));
    }
    catch (DbUpdateException)
    {
        await transaction.RollbackAsync();

        TempData["ErrorMessage"] =
            "An error occurred while deleting the veterinarian.";

        return RedirectToAction(nameof(Index));
    }
}

    // GET: AdminVeterinarians/AssignServices/5
[HttpGet]
public async Task<IActionResult> AssignServices(int id)
{
    var veterinarian = await _context.Veterinarians
        .Include(v => v.User)
        .Include(v => v.VeterinarianServices)
        .AsNoTracking()
        .FirstOrDefaultAsync(v => v.Id == id);

    if (veterinarian == null)
    {
        return NotFound();
    }

    var model = new AssignServicesViewModel
    {
        VeterinarianId = veterinarian.Id,

        VeterinarianName =
            $"{veterinarian.User.FirstName} {veterinarian.User.LastName}",

        SelectedServiceIds = veterinarian.VeterinarianServices
            .Select(vs => vs.ServiceId)
            .ToList()
    };

    await LoadAvailableServicesAsync(model);

    return View(model);
}

// POST: AdminVeterinarians/AssignServices/5
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> AssignServices(
    int id, AssignServicesViewModel model)
{
    if (id != model.VeterinarianId)
    {
        return BadRequest();
    }

    await using var transaction =
        await _context.Database.BeginTransactionAsync();

    var veterinarian = await _context.Veterinarians
        .Include(v => v.User)
        .Include(v => v.VeterinarianServices)
        .FirstOrDefaultAsync(v => v.Id == id);

    if (veterinarian == null)
    {
        return NotFound();
    }

    model.VeterinarianName =
        $"{veterinarian.User.FirstName} {veterinarian.User.LastName}";

    await LoadAvailableServicesAsync(model);

    var currentIds = veterinarian.VeterinarianServices
        .Select(vs => vs.ServiceId)
        .ToHashSet();

    var selectedIds = model.SelectedServiceIds
        .Distinct()
        .ToHashSet();

    var allowedIds = model.AvailableServices
        .Where(s => s.IsActive || currentIds.Contains(s.Id))
        .Select(s => s.Id)
        .ToHashSet();

    if (!selectedIds.IsSubsetOf(allowedIds))
    {
        ModelState.AddModelError(
            string.Empty,
            "One or more selected services are invalid or inactive.");
    }

    if (!ModelState.IsValid)
    {
        return View(model);
    }

    var assignmentsToRemove = veterinarian.VeterinarianServices
        .Where(vs => !selectedIds.Contains(vs.ServiceId))
        .ToList();

    // Protect pending and approved appointments before removing services.
    var removedServiceIds = assignmentsToRemove
        .Select(vs => vs.ServiceId)
        .ToList();

    if (removedServiceIds.Count > 0)
    {
        var clinicNow = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul"));

        var affectedServiceIds = await _context.Appointments
            .AsNoTracking()
            .Where(a => a.VeterinarianId == id &&
                removedServiceIds.Contains(a.ServiceId) &&
                a.EndTime > clinicNow &&
                (a.Status == AppointmentStatus.Pending ||
                 a.Status == AppointmentStatus.Approved))
            .Select(a => a.ServiceId)
            .Distinct()
            .ToListAsync();

        if (affectedServiceIds.Count > 0)
        {
            var affectedNames = model.AvailableServices
                .Where(s => affectedServiceIds.Contains(s.Id))
                .Select(s => s.Name);

            ModelState.AddModelError(
                string.Empty,
                "The following services cannot be removed because " +
                "existing appointments would be affected: " +
                string.Join(", ", affectedNames));

            return View(model);
        }
    }

    _context.VeterinarianServices.RemoveRange(assignmentsToRemove);

    var assignmentsToAdd = selectedIds
        .Except(currentIds)
        .Select(serviceId => new VeterinarianService
        {
            VeterinarianId = id,
            ServiceId = serviceId
        })
        .ToList();

    _context.VeterinarianServices.AddRange(assignmentsToAdd);

    try
    {
        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        TempData["SuccessMessage"] =
            "Service assignments updated successfully.";

        return RedirectToAction(nameof(Index));
    }
    catch (DbUpdateException)
    {
        await transaction.RollbackAsync();

        ModelState.AddModelError(
            string.Empty,
            "An error occurred while updating service assignments.");

        return View(model);
    }
}

// Helper method
private async Task LoadAvailableServicesAsync(
    AssignServicesViewModel model)
{
    model.AvailableServices = await _context.Services
        .AsNoTracking()
        .OrderBy(s => s.Name)
        .Select(s => new ServiceSelectionViewModel
        {
            Id = s.Id,
            Name = s.Name,
            Price = s.Price,
            DurationInMinutes = s.DurationInMinutes,
            IsActive = s.IsActive
        })
        .ToListAsync();
}
}