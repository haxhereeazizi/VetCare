using System.ComponentModel.DataAnnotations;

namespace VetCare.Models;

public class Availability
{
    public int Id { get; set; }

    public int VeterinarianId { get; set; }

    public Veterinarian Veterinarian { get; set; } = null!;

    [Required]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    public TimeOnly StartTime { get; set; }

    [Required]
    public TimeOnly EndTime { get; set; }

    public bool IsActive { get; set; } = true;
}