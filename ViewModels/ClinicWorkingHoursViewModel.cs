using System.ComponentModel.DataAnnotations;

namespace VetCare.ViewModels;

public class ClinicWorkingHoursViewModel
{
    public List<ClinicWorkingHourItemViewModel> Days
        { get; set; } = new List<ClinicWorkingHourItemViewModel>();
}

public class ClinicWorkingHourItemViewModel : IValidatableObject
{
    [Required]
    [EnumDataType(typeof(DayOfWeek))]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "Opening Time")]
    public TimeOnly OpeningTime { get; set; }
        = new TimeOnly(9, 0);

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "Closing Time")]
    public TimeOnly ClosingTime { get; set; }
        = new TimeOnly(18, 0);

    [Display(Name = "Is Open")]
    public bool IsOpen { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (IsOpen && OpeningTime >= ClosingTime)
        {
            yield return new ValidationResult(
                "Closing time must be later than opening time.",
                new[] { nameof(ClosingTime) });
        }
    }
}