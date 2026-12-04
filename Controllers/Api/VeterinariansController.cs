using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.DTOs;
using VetCare.Models;

namespace VetCare.Controllers.Api;

[ApiController]
[Route("api/veterinarians")]
public class VeterinariansController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public VeterinariansController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/veterinarians
    [HttpGet]
    public async Task<ActionResult<List<VeterinarianDto>>>
        GetVeterinarians(
            [FromQuery] string? search,
            [FromQuery] string? specialization,
            [FromQuery] int? serviceId)
    {
        if (serviceId.HasValue && serviceId.Value <= 0)
        {
            return BadRequest(new
            {
                message = "Invalid service ID."
            });
        }

        var query = _context.Veterinarians
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();

            query = query.Where(v =>
                (v.User.FirstName + " " + v.User.LastName)
                    .ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(specialization))
        {
            var term = specialization.Trim().ToLower();

            query = query.Where(v =>
                v.Specialization.ToLower().Contains(term));
        }

        if (serviceId.HasValue)
        {
            query = query.Where(v =>
                v.VeterinarianServices.Any(vs =>
                    vs.ServiceId == serviceId.Value &&
                    vs.Service.IsActive));
        }

        var veterinarians = await ProjectVeterinarians(
            query.OrderBy(v => v.User.FirstName)
                 .ThenBy(v => v.User.LastName))
            .ToListAsync();

        return Ok(veterinarians);
    }

    // GET: api/veterinarians/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinarianDto>>
        GetVeterinarian(int id)
    {
        var query = _context.Veterinarians
            .AsNoTracking()
            .Where(v => v.Id == id);

        var veterinarian = await ProjectVeterinarians(query)
            .FirstOrDefaultAsync();

        if (veterinarian == null)
        {
            return NotFound(new
            {
                message = "Veterinarian not found."
            });
        }

        return Ok(veterinarian);
    }

    private static IQueryable<VeterinarianDto>
        ProjectVeterinarians(
            IQueryable<Veterinarian> query)
    {
        return query.Select(v => new VeterinarianDto
        {
            Id = v.Id,

            FullName = v.User.FirstName + " " +
                       v.User.LastName,

            Specialization = v.Specialization,

            Biography = v.Biography,

            Services = v.VeterinarianServices
                .Where(vs => vs.Service.IsActive)
                .OrderBy(vs => vs.Service.Name)
                .Select(vs => new ServiceDto
                {
                    Id = vs.Service.Id,
                    Name = vs.Service.Name,
                    Description = vs.Service.Description,
                    Price = vs.Service.Price,
                    DurationInMinutes =
                        vs.Service.DurationInMinutes
                })
                .ToList()
        });
    }
}