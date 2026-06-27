using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class ProviderLocationHistory
{
    public int HistoryId { get; set; }

    public int? ProviderId { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    public DateTime? RecordedTime { get; set; }

    public virtual ProviderProfile? Provider { get; set; }
}
