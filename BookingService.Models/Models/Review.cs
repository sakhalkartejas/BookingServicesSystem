using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class Review
{
    public int ReviewId { get; set; }

    public int? BookingId { get; set; }

    public int? UserId { get; set; }

    public int? ProviderId { get; set; }

    public int Rating { get; set; }

    public string? ReviewText { get; set; }

    public DateTime? ReviewDate { get; set; }

    public virtual Booking? Booking { get; set; }

    public virtual ProviderProfile? Provider { get; set; }

    public virtual AppUser? User { get; set; }
}
