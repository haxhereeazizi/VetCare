namespace VetCare.DTOs;

public class AppointmentResult
{
    public bool Success { get; init; }

    public string Message { get; init; } = string.Empty;

    public int? AppointmentId { get; init; }

    public static AppointmentResult Ok(
        int appointmentId,
        string message)
    {
        return new AppointmentResult
        {
            Success = true,
            Message = message,
            AppointmentId = appointmentId
        };
    }

    public static AppointmentResult Fail(string message)
    {
        return new AppointmentResult
        {
            Success = false,
            Message = message
        };
    }
}