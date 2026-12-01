using Microsoft.AspNetCore.Mvc.Rendering;
using VetCare.DTOs;

namespace VetCare.ViewModels;

public class AppointmentViewModel : AppointmentRequest
{
    public int Id { get; set; }

    public List<SelectListItem> Pets { get; set; }
        = new List<SelectListItem>();

    public List<SelectListItem> Services { get; set; }
        = new List<SelectListItem>();

    public List<SelectListItem> Veterinarians { get; set; }
        = new List<SelectListItem>();
}