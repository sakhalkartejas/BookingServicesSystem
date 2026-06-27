using System.ComponentModel.DataAnnotations;

namespace BookingService.UI.Models.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Full Name is required")]
        public string? FullName { get; set; }

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Enter valid email")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Password is required")]

        [RegularExpression(
        @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[@@$!%*?&])[A-Za-z\d@@$!%*?&]{8,}$",
        ErrorMessage = "Password must contain uppercase, lowercase, number and special character")]
        public string? Password { get; set; }

        [Required(ErrorMessage = "Confirm Password is required")]

        [Compare("Password",
        ErrorMessage = "Passwords do not match")]
        public string? ConfirmPassword { get; set; }

        [Required(ErrorMessage = "Please select role")]
        public string? Role { get; set; }
    }
}