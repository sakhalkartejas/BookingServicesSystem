using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class FraudDetection
{
    public int FraudId { get; set; }

    public int? UserId { get; set; }

    public int? BookingId { get; set; }

    public string? FraudReason { get; set; }

    public decimal? FraudScore { get; set; }

    public bool? IsBlocked { get; set; }

    public DateTime? CreatedDate { get; set; }

    public virtual Booking? Booking { get; set; }

    public virtual AppUser? User { get; set; }
}
