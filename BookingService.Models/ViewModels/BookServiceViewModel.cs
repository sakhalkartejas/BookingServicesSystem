using System;

namespace BookingService.Models.ViewModels
{
    public class BookServiceViewModel
    {
        public int ServiceId { get; set; }

        public string ServiceName { get; set; } = string.Empty;

        // ==========================
        // PRICING
        // ==========================
        public decimal UnitPrice { get; set; }

        public int Quantity { get; set; } = 1;

        public decimal TotalAmount { get; set; }

        // ==========================
        // COUPON SYSTEM
        // ==========================
        public int? CouponId { get; set; }

        public string? AppliedCouponCode { get; set; }

        public decimal DiscountPercent { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal FinalAmount { get; set; }

        // ==========================
        // USER INFO
        // ==========================
        public string UserName { get; set; } = string.Empty;

        public string PhoneNumber { get; set; } = string.Empty;

        // ==========================
        // BOOKING DETAILS
        // ==========================
        public DateTime ServiceDate { get; set; }

        public string ServiceTime { get; set; } = string.Empty;

        public string Address { get; set; } = string.Empty;
    }
}
