using System.ComponentModel.DataAnnotations;

namespace VetCare.Models;

public class Pet
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string Species { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Breed { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Birth Date")]
    public DateTime? BirthDate { get; set; }

    [Required]
    [Range(0.01, 2000,
        ErrorMessage = "Weight must be between 0.01 and 2000 kg.")]
    [Display(Name = "Weight (kg)")]
    public decimal Weight { get; set; }

    [MaxLength(20)]
    public string? Gender { get; set; }

    // Foreign key
    public string OwnerId { get; set; } = string.Empty;

    // Navigation properties
    public ApplicationUser Owner { get; set; } = null!;

    public ICollection<Appointment> Appointments { get; set; }
        = new List<Appointment>();

    public ICollection<Vaccination> Vaccinations { get; set; }
        = new List<Vaccination>();
}