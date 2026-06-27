using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class ProviderEarningsViewModel
    {
        public int BookingId { get; set; }

        public string ServiceName { get; set; } = "";
        public string CustomerName { get; set; } = "";

        public DateTime? PaymentDate { get; set; }

        public decimal Amount { get; set; }

        public string PaymentStatus { get; set; } = "";

        public string BookingStatus { get; set; } = "";
    }
}
