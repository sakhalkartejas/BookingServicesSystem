using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class ProviderLocationViewModel
    {
        public int ProviderId { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string? ProfileImage { get; set; }

        public bool IsAvailable { get; set; }

        // Full address of the provider (street, city, postal etc.)
        public string Address { get; set; } = string.Empty;

        public decimal? CurrentLatitude { get; set; }

        public decimal? CurrentLongitude { get; set; }

        // NOTE: WorkingArea removed in favor of Address

        public DateTime? LastUpdated { get; set; }
    }
}
