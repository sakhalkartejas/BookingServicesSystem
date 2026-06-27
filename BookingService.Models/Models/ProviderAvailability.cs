using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class ProviderAvailability
{
    public int AvailabilityId { get; set; }

    public int? ProviderId { get; set; }

    public DateOnly? AvailableDate { get; set; }

    public TimeOnly? StartTime { get; set; }

    public TimeOnly? EndTime { get; set; }

    public string? Status { get; set; }

    public virtual ProviderProfile? Provider { get; set; }
}
