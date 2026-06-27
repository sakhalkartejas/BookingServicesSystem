using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class ProviderViewModel
    {
        public int ProviderId { get; set; }

        public int UserId { get; set; }

        public string FullName { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string PhoneNumber { get; set; } = null!;

        public string? ProfileImage { get; set; }

        public int ExperienceYears { get; set; }

        public string? Skills { get; set; }

        public List<CategoryViewModel>? Categories { get; set; }
        public List<ServiceViewModel>? Services { get; set; }

        public decimal? Rating { get; set; }

        public bool IsAvailable { get; set; }

        public string Status { get; set; } = null!;
    }
}

