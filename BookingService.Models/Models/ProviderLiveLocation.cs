using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class ProviderLiveLocation
{
    public int LocationId { get; set; }

    public int? ProviderId { get; set; }

    public decimal? Latitude { get; set; }

    public decimal? Longitude { get; set; }

    public DateTime? UpdatedTime { get; set; }

    public virtual ProviderProfile? Provider { get; set; }
}
