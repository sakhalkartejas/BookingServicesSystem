using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class UserProviderTrackingViewModel
    {
        public int BookingId { get; set; }

        public int ProviderId { get; set; }

        public string ProviderName { get; set; } = "";

        public string ServiceName { get; set; } = "";

        public decimal ProviderLatitude { get; set; }

        public decimal ProviderLongitude { get; set; }

        public decimal UserLatitude { get; set; }

        public decimal UserLongitude { get; set; }
    }
}
