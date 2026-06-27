namespace BookingService.Models.ViewModels
{
    public class UserPaymentViewModel
    {
        public int PaymentId { get; set; }

        public int BookingId { get; set; }

        public string ServiceName { get; set; } = "";

        public string ProviderName { get; set; } = "";

        public decimal? Amount { get; set; }

        public string PaymentMethod { get; set; } = "";

        public string PaymentStatus { get; set; } = "";

        public string TransactionId { get; set; } = "";

        public DateTime? PaymentDate { get; set; }
    }
}