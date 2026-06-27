using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


    namespace BookingService.Models.ViewModels
    {
        public class UserBookingViewModel
        {
            public int BookingId { get; set; }

            public string? ServiceName { get; set; }

            public string? CategoryName { get; set; }

            public string? ProviderName { get; set; }

            public DateTime? BookingDate { get; set; }

            public DateTime? ServiceDate { get; set; }

            public string? ServiceTime { get; set; }

            public string? BookingAddress { get; set; }

            public decimal? TotalAmount { get; set; }

            public string? BookingStatus { get; set; }

            public bool? IsOtpVerified { get; set; }

            public bool ShowConfirmationButtons { get; set; }
        // Indicates whether a review by this user already exists for the booking
        public bool HasReview { get; set; }

        // Indicates whether the user is allowed to give a review (e.g. paid or completed and not reviewed yet)
        public bool CanGiveReview { get; set; }
        // Coupon info
        public string? AppliedCouponCode { get; set; }
        public decimal? DiscountPercent { get; set; }
        }
    }

