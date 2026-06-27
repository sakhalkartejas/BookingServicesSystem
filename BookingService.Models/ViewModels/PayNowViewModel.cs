using System;

namespace BookingService.Models.ViewModels
{
    public class PayNowViewModel
    {
        public int BookingId { get; set; }

        public string ServiceName { get; set; } = string.Empty;

        public string ProviderName { get; set; } = string.Empty;

        public decimal? Amount { get; set; }

        public string BookingStatus { get; set; } = string.Empty;

        public string PaymentMethod { get; set; } = string.Empty;

        // ADD THESE

        public DateTime? ServiceDate { get; set; }

        public string ServiceTime { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;
    }
}