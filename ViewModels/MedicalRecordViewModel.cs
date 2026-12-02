using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VetCare.DTOs;

namespace VetCare.ViewModels;

public class MedicalRecordViewModel : MedicalRecordRequest
{
    public int AppointmentId { get; set; }

    [BindNever]
    [ValidateNever]
    public string PetName { get; set; } = string.Empty;

    [BindNever]
    [ValidateNever]
    public string ServiceName { get; set; } = string.Empty;

    [BindNever]
    [ValidateNever]
    public DateTime AppointmentStartTime { get; set; }

    [BindNever]
    [ValidateNever]
    public DateTime AppointmentEndTime { get; set; }
}