using System.ComponentModel.DataAnnotations;

namespace VetCare.DTOs;

public class AppointmentRequest
{
    [Range(1, int.MaxValue,
        ErrorMessage = "Please select a pet.")]
    public int PetId { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Please select a service.")]
    public int ServiceId { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Please select a veterinarian.")]
    public int VeterinarianId { get; set; }

    [Required(ErrorMessage = "Appointment date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Appointment Date")]
    public DateTime? AppointmentDate { get; set; }

    [Required(ErrorMessage = "Start time is required.")]
    [DataType(DataType.Time)]
    [Display(Name = "Start Time")]
    public TimeOnly? StartTime { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}