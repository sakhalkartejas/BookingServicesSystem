using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class UserViewModel
    {
        public int UserId { get; set; }

        public string FullName { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string PhoneNumber { get; set; } = null!;

        public string City { get; set; } = null!;

        // Full address for display in admin details
        public string Address { get; set; } = string.Empty;

        public string? ProfileImage { get; set; }

        public string Role { get; set; } = null!;

        public string Status { get; set; } = null!;
    }
}
