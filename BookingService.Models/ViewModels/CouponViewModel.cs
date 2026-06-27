using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class CouponViewModel
    {
        public int CouponId { get; set; }

        public string? CouponCode { get; set; }

        public decimal? DiscountPercent { get; set; }

        public DateTime? ExpiryDate { get; set; }

        public bool? IsActive { get; set; }
    }
}
