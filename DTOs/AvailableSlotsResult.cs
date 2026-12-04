namespace VetCare.DTOs;

public class AvailableSlotsResult
{
    public bool Success { get; init; }

    public string Message { get; init; } = string.Empty;

    public int VeterinarianId { get; init; }

    public int ServiceId { get; init; }

    public DateTime Date { get; init; }

    public int DurationInMinutes { get; init; }

    public decimal Price { get; init; }

    public List<AvailableSlotDto> Slots { get; init; } = new();
}