using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class Notify
{
    public int NotificationId { get; set; }

    public int? UserId { get; set; }

    public string? NotificationText { get; set; }

    public DateTime? NotificationDate { get; set; }

    public bool? IsRead { get; set; }

    public virtual AppUser? User { get; set; }
}
