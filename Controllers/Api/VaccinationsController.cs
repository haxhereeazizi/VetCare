using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetCare.Constants;
using VetCare.DTOs;
using VetCare.Models;
using VetCare.Services.Interfaces;

namespace VetCare.Controllers.Api;

[ApiController]
[Route("api/vaccinations")]
[Authorize(Roles = RoleNames.PetOwner)]
public class VaccinationsController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IVaccinationService _vaccinationService;

    public VaccinationsController(
        UserManager<ApplicationUser> userManager,
        IVaccinationService vaccinationService)
    {
        _userManager = userManager;
        _vaccinationService = vaccinationService;
    }

    // GET: api/vaccinations
    [HttpGet]
    public async Task<ActionResult<VaccinationScheduleResult>>
        GetVaccinations(
            [FromQuery] int? petId,
            [FromQuery] string? status)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
        {
            return Unauthorized();
        }

        if (petId.HasValue && petId.Value <= 0)
        {
            return BadRequest(new
            {
                message = "Invalid pet ID."
            });
        }

        var result = await _vaccinationService
            .GetScheduleAsync(ownerId, petId, status);

        if (!result.Success)
        {
            if (result.Message == "Pet not found.")
            {
                return NotFound(result);
            }

            return BadRequest(result);
        }

        return Ok(result);
    }

    // GET: api/vaccinations/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VaccinationDto>>
        GetVaccination(int id)
    {
        var ownerId = _userManager.GetUserId(User);

        if (ownerId == null)
        {
            return Unauthorized();
        }

        var vaccination = await _vaccinationService
            .GetVaccinationAsync(ownerId, id);

        if (vaccination == null)
        {
            return NotFound(new
            {
                message = "Vaccination not found."
            });
        }

        return Ok(vaccination);
    }
}