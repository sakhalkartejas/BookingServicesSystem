using System.ComponentModel.DataAnnotations;

namespace BookingService.UI.Models.ViewModels
{
    public class ForgotPasswordViewModel
    {
        [Required]
        [EmailAddress]
        public string? Email { get; set; }
    }
}