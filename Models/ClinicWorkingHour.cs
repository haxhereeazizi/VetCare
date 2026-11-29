using System.ComponentModel.DataAnnotations;

namespace VetCare.Models;

public class ClinicWorkingHour
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Day of Week")]
    public DayOfWeek DayOfWeek { get; set; }

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "Opening Time")]
    public TimeOnly OpeningTime { get; set; }

    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "Closing Time")]
    public TimeOnly ClosingTime { get; set; }

    [Display(Name = "Is Open")]
    public bool IsOpen { get; set; } = true;
}