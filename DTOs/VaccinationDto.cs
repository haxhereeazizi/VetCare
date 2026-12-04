namespace VetCare.DTOs;

public class VaccinationDto
{
    public int Id { get; set; }

    public int PetId { get; set; }

    public string PetName { get; set; } = string.Empty;

    public string PetSpecies { get; set; } = string.Empty;

    public string PetBreed { get; set; } = string.Empty;

    public string VeterinarianName { get; set; } = string.Empty;

    public string VaccineName { get; set; } = string.Empty;

    public DateTime VaccinationDate { get; set; }

    public DateTime? NextVaccinationDate { get; set; }

    public string? Notes { get; set; }

    public string ScheduleStatus { get; set; } = string.Empty;

    public int? DaysUntilNextVaccination { get; set; }
}