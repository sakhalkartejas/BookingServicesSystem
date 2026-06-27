using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class Complaint
{
    public int ComplaintId { get; set; }

    public int? UserId { get; set; }

    public int? BookingId { get; set; }

    public string? ComplaintText { get; set; }

    public string? ComplaintStatus { get; set; }

    public DateTime? ComplaintDate { get; set; }

    public virtual Booking? Booking { get; set; }

    public virtual AppUser? User { get; set; }
}
