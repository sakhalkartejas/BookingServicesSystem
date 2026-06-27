using System.ComponentModel.DataAnnotations;

namespace BookingService.Models.ViewModels
{
    public class ServiceViewModel
    {
        public int ServiceId { get; set; }

        [Required(ErrorMessage = "Please select category")]
        public int? CategoryId { get; set; }

        public string? CategoryName { get; set; }

        [Required(ErrorMessage = "Service name is required")]
        [StringLength(100)]
        public string? ServiceName { get; set; }

        [Required(ErrorMessage = "Description is required")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "Price is required")]
        [Range(1, 999999,
            ErrorMessage = "Only numbers are allowed")]
        public decimal? Price { get; set; }

        public string? ServiceImage { get; set; }

        public bool IsActive { get; set; }

        public bool IsWishlisted { get; set; }

        public List<Category>? CategoryList { get; set; }
    }
}