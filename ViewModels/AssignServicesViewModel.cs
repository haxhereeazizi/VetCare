using System.ComponentModel.DataAnnotations;

namespace VetCare.ViewModels;

public class AssignServicesViewModel
{
    [Range(1, int.MaxValue)]
    public int VeterinarianId { get; set; }

    public string VeterinarianName { get; set; }
        = string.Empty;

    public List<int> SelectedServiceIds { get; set; }
        = new List<int>();

    public List<ServiceSelectionViewModel> AvailableServices
        { get; set; } = new List<ServiceSelectionViewModel>();
}

public class ServiceSelectionViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int DurationInMinutes { get; set; }

    public bool IsActive { get; set; }
}