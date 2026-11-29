using System.ComponentModel.DataAnnotations;

namespace VetCare.ViewModels;

public class ServiceViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Service name is required.")]
    [MaxLength(100)]
    [Display(Name = "Service Name")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [Required]
    [Range(0, 1000000,
        ErrorMessage = "Price must be between 0 and 1000000.")]
    [Display(Name = "Price (TL)")]
    public decimal Price { get; set; }

    [Required]
    [Range(1, 480,
        ErrorMessage = "Duration must be between 1 and 480 minutes.")]
    [Display(Name = "Duration (minutes)")]
    public int DurationInMinutes { get; set; } = 30;

    [Display(Name = "Is Active")]
    public bool IsActive { get; set; } = true;
}