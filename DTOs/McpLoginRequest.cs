using System.ComponentModel.DataAnnotations;

namespace VetCare.DTOs;

public class McpLoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}