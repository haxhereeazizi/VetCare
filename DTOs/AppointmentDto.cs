namespace VetCare.DTOs;

public class AppointmentDto
{
    public int Id { get; set; }

    public int PetId { get; set; }

    public string PetName { get; set; } = string.Empty;

    public int VeterinarianId { get; set; }

    public string VeterinarianName { get; set; } = string.Empty;

    public int ServiceId { get; set; }

    public string ServiceName { get; set; } = string.Empty;

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    public decimal Price { get; set; }

    public int DurationInMinutes { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }
}