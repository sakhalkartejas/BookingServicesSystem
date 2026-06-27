namespace BookingService.Models.ViewModels
{
    public class BookingDetailsViewModel
    {
        public int BookingId { get; set; }

        public string? ServiceName { get; set; }

        public string? ServiceImage { get; set; }

        public string? ProviderName { get; set; }

        public string? ProviderPhone { get; set; }

        public DateTime? BookingDate { get; set; }

        public DateTime? ServiceDate { get; set; }

        public string? ServiceTime { get; set; }

        public string? BookingAddress { get; set; }

        public decimal? TotalAmount { get; set; }

        // Coupon info
        public string? AppliedCouponCode { get; set; }
        public decimal? DiscountPercent { get; set; }
        public decimal? DiscountAmount { get; set; }

        public string BookingStatus { get; set; } = string.Empty;

        public bool? IsOtpVerified { get; set; }

        public string? PaymentStatus { get; set; }

        public string? TransactionId { get; set; }

        public List<BookingHistoryItemViewModel> History { get; set; }
            = new();
    }

    public class BookingHistoryItemViewModel
    {
        public string? Status { get; set; }

        public DateTime? UpdatedDate { get; set; }

        public string? Remarks { get; set; }
    }
}