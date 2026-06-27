using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class Wishlist
{
    public int WishlistId { get; set; }

    public int? UserId { get; set; }

    public int? ServiceId { get; set; }

    public DateTime? AddedDate { get; set; }

    public virtual Service? Service { get; set; }

    public virtual AppUser? User { get; set; }
}
