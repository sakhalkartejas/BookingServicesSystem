using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace BookingService.Models.ViewModels
{
    public class ProviderProfileViewModel
    {
        public int ProviderId { get; set; }

        // =========================
        // PERSONAL INFO
        // =========================

        [Required(ErrorMessage = "Full name is required")]
        [Display(Name = "Full Name")]
        [StringLength(200, ErrorMessage = "Full name cannot exceed 200 characters")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Phone number is required")]
        [Display(Name = "Phone Number")]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "Phone number must be 10 digits")]
        [RegularExpression(@"^[6-9]\d{9}$",
            ErrorMessage = "Enter valid 10-digit Indian mobile number")]
        public string PhoneNumber { get; set; } = "";

        // =========================
        // PROVIDER DETAILS
        // =========================

        [Range(0, 50, ErrorMessage = "Experience must be between 0 and 50 years")]
        [Display(Name = "Experience (Years)")]
        public int ExperienceYears { get; set; }

        [StringLength(500, ErrorMessage = "Skills cannot exceed 500 characters")]
        public string? Skills { get; set; }

        [Required(ErrorMessage = "Address is required")]
        [StringLength(300, ErrorMessage = "Address cannot exceed 300 characters")]
        public string? Address { get; set; }

        [Display(Name = "Aadhaar Number")]
        // Accept either 12 continuous digits or formatted with hyphens (1234-5678-9012)
        [RegularExpression(@"^(\d{12}|\d{4}-\d{4}-\d{4})$",
            ErrorMessage = "Aadhaar must be 12 digits or formatted as 1234-5678-9012")]
        public string? AadhaarNumber { get; set; }

        // =========================
        // IMAGE
        // =========================

        public string? ProfileImage { get; set; }
        public IFormFile? ImageFile { get; set; }

        // =========================
        // CATEGORY & SERVICE
        // =========================

        public List<int> SelectedCategoryIds { get; set; } = new();
        public List<int> SelectedServiceIds { get; set; } = new();

        public List<CategoryViewModel> Categories { get; set; } = new();
        public List<ServiceViewModel> Services { get; set; } = new();
    }
}