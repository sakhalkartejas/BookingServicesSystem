using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class ProviderGpsTrackingViewModel
    {
        public int BookingId { get; set; }

        public int ProviderId { get; set; }

        public int UserId { get; set; }

        public string CustomerName { get; set; } = "";

        public decimal? ProviderLatitude { get; set; }

        public decimal? ProviderLongitude { get; set; }

        public decimal? UserLatitude { get; set; }

        public decimal? UserLongitude { get; set; }

        public double DistanceKm { get; set; }

        public DateTime? LastUpdated { get; set; }
    }
}
