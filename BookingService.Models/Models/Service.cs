using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class Service
{
    public int ServiceId { get; set; }

    public int? CategoryId { get; set; }

    public string ServiceName { get; set; } = null!;

    public string? Description { get; set; }

    public decimal? Price { get; set; }

    public string? ServiceImage { get; set; }

    public bool? IsActive { get; set; }

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual Category? Category { get; set; }

    public virtual ICollection<ProviderService> ProviderServices { get; set; } = new List<ProviderService>();

    public virtual ICollection<Wishlist> Wishlists { get; set; } = new List<Wishlist>();
}
