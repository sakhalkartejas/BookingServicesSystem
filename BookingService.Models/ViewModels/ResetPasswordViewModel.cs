using System.ComponentModel.DataAnnotations;

namespace BookingService.UI.Models.ViewModels
{
    public class ResetPasswordViewModel
    {
        [Required]
        public string? Email { get; set; }

        [RegularExpression(
         @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@@$!%*?&])[A-Za-z\d@@$!%*?&]{8,}$",
         ErrorMessage = "Password must contain uppercase, lowercase, number and special character")]
        public string? NewPassword { get; set; }

        [Required(ErrorMessage = "Confirm Password is required")]

        [Compare("NewPassword",
        ErrorMessage = "Passwords do not match")]
        public string? ConfirmPassword { get; set; }
    }
}