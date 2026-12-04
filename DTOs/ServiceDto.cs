namespace VetCare.DTOs;

public class ServiceDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public int DurationInMinutes { get; set; }
}