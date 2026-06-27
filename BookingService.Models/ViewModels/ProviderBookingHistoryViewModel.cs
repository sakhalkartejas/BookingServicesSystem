using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class ProviderBookingHistoryViewModel
    {
        public int BookingId { get; set; }

        public string CustomerName { get; set; } = "";

        public string ServiceName { get; set; } = "";

        public DateTime ServiceDate { get; set; }

        public string ServiceTime { get; set; } = "";

        public string Address { get; set; } = "";

        public decimal Amount { get; set; }

        public string BookingStatus { get; set; } = "";
    }
}
