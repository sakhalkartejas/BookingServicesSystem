using System.ComponentModel.DataAnnotations;

namespace BookingService.Models.ViewModels
{
    public class CategoryViewModel
    {
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Category name is required")]

        [StringLength(100,
            ErrorMessage = "Category name cannot exceed 100 characters")]

        public string? CategoryName { get; set; }

        public string? CategoryImage { get; set; }

        public bool IsActive { get; set; }
    }
}
