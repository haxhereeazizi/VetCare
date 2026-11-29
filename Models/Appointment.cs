using System.ComponentModel.DataAnnotations;

namespace VetCare.Models;

public class Appointment
{
    public int Id { get; set; }

    // Pet relationship
    public int PetId { get; set; }

    public Pet Pet { get; set; } = null!;

    // Veterinarian relationship
    public int VeterinarianId { get; set; }

    public Veterinarian Veterinarian { get; set; } = null!;

    // Service relationship
    public int ServiceId { get; set; }

    public Service Service { get; set; } = null!;

    [Range(0, 1000000)]
    public decimal Price { get; set; }

    [Range(1, 480)]
    [Display(Name = "Duration (minutes)")]
    public int DurationInMinutes { get; set; }

    [Required]
    public DateTime StartTime { get; set; }

    [Required]
    public DateTime EndTime { get; set; }

    public AppointmentStatus Status { get; set; }
        = AppointmentStatus.Pending;

    [MaxLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;

    public MedicalRecord? MedicalRecord { get; set; }
}