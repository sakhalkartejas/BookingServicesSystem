using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class BookingHistory
{
    public int HistoryId { get; set; }

    public int? BookingId { get; set; }

    public string? Status { get; set; }

    public DateTime? UpdatedDate { get; set; }

    public string? Remarks { get; set; }

    public virtual Booking? Booking { get; set; }
}
