using System.ComponentModel.DataAnnotations;

namespace VetCare.ViewModels;

public class PetViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Pet name is required.")]
    [StringLength(100)]
    [Display(Name = "Pet Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Species is required.")]
    [StringLength(50)]
    public string Species { get; set; } = string.Empty;

    [Required(ErrorMessage = "Breed is required.")]
    [StringLength(100)]
    public string Breed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Birth date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Birth Date")]
    public DateTime? BirthDate { get; set; }

    [Required(ErrorMessage = "Weight is required.")]
    [Range(0.01, 2000,
        ErrorMessage = "Weight must be between 0.01 and 2000 kg.")]
    [Display(Name = "Weight (kg)")]
    public decimal Weight { get; set; }

    [Required(ErrorMessage = "Gender is required.")]
    [StringLength(20)]
    public string Gender { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (BirthDate.HasValue &&
            BirthDate.Value.Date > DateTime.Today)
        {
            yield return new ValidationResult(
                "Birth date cannot be in the future.",
                new[] { nameof(BirthDate) });
        }

        if (Gender != "Male" &&
            Gender != "Female" &&
            Gender != "Unknown")
        {
            yield return new ValidationResult(
                "Please select a valid gender.",
                new[] { nameof(Gender) });
        }
    }
}