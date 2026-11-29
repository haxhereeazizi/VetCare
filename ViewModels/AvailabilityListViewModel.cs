using VetCare.Models;

namespace VetCare.ViewModels;

public class AvailabilityListViewModel
{
    public int VeterinarianId { get; set; }

    public string VeterinarianName { get; set; }
        = string.Empty;

    public List<Availability> Availabilities { get; set; }
        = new List<Availability>();
}