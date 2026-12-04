using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetCare.Data;
using VetCare.DTOs;

namespace VetCare.Controllers.Api;

[ApiController]
[Route("api/services")]
public class ServicesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ServicesController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/services
    [HttpGet]
    public async Task<ActionResult<List<ServiceDto>>> GetServices(
        [FromQuery] string? search,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] int? maxDuration)
    {
        if (minPrice < 0 ||
            maxPrice < 0 ||
            maxDuration <= 0)
        {
            return BadRequest(new
            {
                message = "Invalid filter values."
            });
        }

        if (minPrice.HasValue &&
            maxPrice.HasValue &&
            minPrice.Value > maxPrice.Value)
        {
            return BadRequest(new
            {
                message = "Minimum price cannot exceed maximum price."
            });
        }

        var query = _context.Services
            .AsNoTracking()
            .Where(s => s.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim().ToLower();

            query = query.Where(s =>
                s.Name.ToLower().Contains(searchTerm) ||
                (s.Description != null &&
                 s.Description.ToLower().Contains(searchTerm)));
        }

        if (minPrice.HasValue)
        {
            query = query.Where(s =>
                s.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(s =>
                s.Price <= maxPrice.Value);
        }

        if (maxDuration.HasValue)
        {
            query = query.Where(s =>
                s.DurationInMinutes <= maxDuration.Value);
        }

        var services = await query
            .OrderBy(s => s.Name)
            .Select(s => new ServiceDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                Price = s.Price,
                DurationInMinutes = s.DurationInMinutes
            })
            .ToListAsync();

        return Ok(services);
    }

    // GET: api/services/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ServiceDto>> GetService(int id)
    {
        var service = await _context.Services
            .AsNoTracking()
            .Where(s => s.Id == id && s.IsActive)
            .Select(s => new ServiceDto
            {
                Id = s.Id,
                Name = s.Name,
                Description = s.Description,
                Price = s.Price,
                DurationInMinutes = s.DurationInMinutes
            })
            .FirstOrDefaultAsync();

        if (service == null)
        {
            return NotFound(new
            {
                message = "Service not found."
            });
        }

        return Ok(service);
    }
}