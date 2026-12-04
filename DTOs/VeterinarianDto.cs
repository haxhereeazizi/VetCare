namespace VetCare.DTOs;

public class VeterinarianDto
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Specialization { get; set; } = string.Empty;

    public string? Biography { get; set; }

    public List<ServiceDto> Services { get; set; } = new();
}