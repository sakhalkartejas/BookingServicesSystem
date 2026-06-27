using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class CouponMaster
{
    public int CouponId { get; set; }

    public string? CouponCode { get; set; }

    public decimal? DiscountPercent { get; set; }

    public DateTime? ExpiryDate { get; set; }

    public bool? IsActive { get; set; }
}
