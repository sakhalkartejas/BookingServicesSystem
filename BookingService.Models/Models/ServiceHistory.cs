using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class ServiceHistory
{
    public int HistoryId { get; set; }

    public int? BookingId { get; set; }

    public int? ProviderId { get; set; }

    public string? ServiceStatus { get; set; }

    public string? Remarks { get; set; }

    public DateTime? UpdatedDate { get; set; }

    public virtual Booking? Booking { get; set; }

    public virtual ProviderProfile? Provider { get; set; }
}
