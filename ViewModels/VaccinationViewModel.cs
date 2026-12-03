using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetCare.ViewModels;

public class VaccinationViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue,
        ErrorMessage = "Please select a pet.")]
    [Display(Name = "Pet")]
    public int PetId { get; set; }

    [Required(ErrorMessage = "Vaccine name is required.")]
    [StringLength(100)]
    [Display(Name = "Vaccine Name")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vaccination date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Vaccination Date")]
    public DateTime? VaccinationDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Next Vaccination Date")]
    public DateTime? NextVaccinationDate { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [BindNever]
    [ValidateNever]
    public List<SelectListItem> Pets { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            "Europe/Istanbul");

        var today = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow, timeZone).Date;

        if (string.IsNullOrWhiteSpace(VaccineName))
        {
            yield return new ValidationResult(
                "Vaccine name is required.",
                new[] { nameof(VaccineName) });
        }

        if (VaccinationDate.HasValue &&
            VaccinationDate.Value.Date > today)
        {
            yield return new ValidationResult(
                "Vaccination date cannot be in the future.",
                new[] { nameof(VaccinationDate) });
        }

        if (VaccinationDate.HasValue &&
            NextVaccinationDate.HasValue &&
            NextVaccinationDate.Value.Date <=
                VaccinationDate.Value.Date)
        {
            yield return new ValidationResult(
                "Next vaccination date must be after the vaccination date.",
                new[] { nameof(NextVaccinationDate) });
        }
    }
}