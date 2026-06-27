using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class Category
{
    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = null!;

    public string? CategoryImage { get; set; }

    public bool? IsActive { get; set; }

    public virtual ICollection<ProviderCategory> ProviderCategories { get; set; } = new List<ProviderCategory>();

    public virtual ICollection<Service> Services { get; set; } = new List<Service>();
}
