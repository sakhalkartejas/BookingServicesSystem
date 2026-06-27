using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class ProviderCategory
{
    public int ProviderCategoryId { get; set; }

    public int ProviderId { get; set; }

    public int CategoryId { get; set; }
}
