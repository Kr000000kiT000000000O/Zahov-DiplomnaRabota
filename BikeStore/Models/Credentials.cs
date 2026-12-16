using System.ComponentModel.DataAnnotations;
namespace BikeStore.Models;

public class Credentials
{
    [Required(ErrorMessage = "Въведи имейл адрес.")]
    [EmailAddress(ErrorMessage = "Въведи валиден имейл адрес.")]
    public string? Email { get; set; }
    [Required(ErrorMessage = "Въведи парола.")]
    public string? Password { get; set; }
    public string? ConfirmPassword { get; set; }
    public bool RememberMe { get; set; }
}
