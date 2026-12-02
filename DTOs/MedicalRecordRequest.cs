using System.ComponentModel.DataAnnotations;

namespace VetCare.DTOs;

public class MedicalRecordRequest
{
    [Required(ErrorMessage = "Diagnosis is required.")]
    [StringLength(500)]
    public string Diagnosis { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Treatment { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }
}