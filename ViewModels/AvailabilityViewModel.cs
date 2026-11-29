using System.ComponentModel.DataAnnotations;

namespace VetCare.ViewModels;

public class AvailabilityViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int VeterinarianId { get; set; }

    public string VeterinarianName { get; set; }
        = string.Empty;

    [Required]
    [EnumDataType(typeof(DayOfWeek))]
    [Display(Name = "Day of Week")]
    public DayOfWeek DayOfWeek { get; set; }
        = DayOfWeek.Monday;

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "Start Time")]
    public TimeOnly StartTime { get; set; }
        = new TimeOnly(9, 0);

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "End Time")]
    public TimeOnly EndTime { get; set; }
        = new TimeOnly(17, 0);

    [Display(Name = "Is Active")]
    public bool IsActive { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (StartTime >= EndTime)
        {
            yield return new ValidationResult(
                "End time must be later than start time.",
                new[] { nameof(EndTime) });
        }
    }
}