namespace VetCare.DTOs;

public class VaccinationScheduleResult
{
    public bool Success { get; init; }

    public string Message { get; init; } = string.Empty;

    public int TotalRecords { get; init; }

    public int OverdueCount { get; init; }

    public int DueTodayCount { get; init; }

    public int UpcomingCount { get; init; }

    public int ScheduledCount { get; init; }

    public int NotScheduledCount { get; init; }

    public List<VaccinationDto> Vaccinations { get; init; } = new();
}
