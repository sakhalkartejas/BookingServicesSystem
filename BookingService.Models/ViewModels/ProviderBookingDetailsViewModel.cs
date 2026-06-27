using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class ProviderBookingDetailsViewModel
    {
        public int BookingId { get; set; }

        public string CustomerName { get; set; } = "";
        public string CustomerPhone { get; set; } = "";

        public string ServiceName { get; set; } = "";

        public string BookingAddress { get; set; } = "";

        public DateTime? ServiceDate { get; set; }
        public string ServiceTime { get; set; } = "";

        public decimal? Amount { get; set; }

        // 🔥 CORE FLOW STATUS
        public string BookingStatus { get; set; } = "";

        // 🔥 PAYMENT INFO (IMPORTANT FOR NEXT STEP)
        public string PaymentStatus { get; set; } = "Pending";

        public bool IsPaid { get; set; }

        // 🔥 UI HELPERS (VERY IMPORTANT)
        public bool CanStart { get; set; }
        public bool CanComplete { get; set; }
        public bool WaitingForCustomerConfirmation { get; set; }

        public List<BookingTimelineStepViewModel> Timeline { get; set; } = new();
    }
}
