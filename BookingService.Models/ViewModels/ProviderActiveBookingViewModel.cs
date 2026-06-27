using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class ProviderActiveBookingViewModel
    {
        public int BookingId { get; set; }

        public string CustomerName { get; set; } = "";

        // Id of the customer (AppUser.UserId) for chat linking
        public int CustomerId { get; set; }

        // Number of unread messages for this booking (for provider as receiver)
        public int UnreadCount { get; set; }

        public string ServiceName { get; set; } = "";

        public DateTime ServiceDate { get; set; }

        public string ServiceTime { get; set; } = "";

        public string Address { get; set; } = "";

        public decimal Amount { get; set; }
    public string BookingStatus { get; set; } = "";
    }
}
