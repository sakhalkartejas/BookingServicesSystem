namespace BookingService.Models.ViewModels
{
    public class UserCouponViewModel
    {
        public int CouponId { get; set; }

        public string CouponCode { get; set; } = "";

        public decimal DiscountPercent { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public bool IsExpired { get; set; }
    }
}