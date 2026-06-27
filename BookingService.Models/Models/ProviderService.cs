using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class ProviderService
{
    public int ProviderServiceId { get; set; }

    public int ProviderId { get; set; }

    public int ServiceId { get; set; }

    public bool IsActive { get; set; } = true;

    public virtual Service? Service { get; set; }

    public virtual ProviderProfile? Provider { get; set; }
}
