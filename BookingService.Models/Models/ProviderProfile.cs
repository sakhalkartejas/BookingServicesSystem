using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class ProviderProfile
{
    public int ProviderId { get; set; }

    public int? UserId { get; set; }

    public int? ExperienceYears { get; set; }

    public string? Skills { get; set; }

    public string? AadhaarNumber { get; set; }

    public bool? IsAvailable { get; set; }

    public decimal? Rating { get; set; }

    public bool? IsVerified { get; set; }

    public int? TotalJobsCompleted { get; set; }

    public decimal? CurrentLatitude { get; set; }

    public decimal? CurrentLongitude { get; set; }

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual ICollection<ProviderAttendance> ProviderAttendances { get; set; } = new List<ProviderAttendance>();

    public virtual ICollection<ProviderAvailability> ProviderAvailabilities { get; set; } = new List<ProviderAvailability>();

    public virtual ICollection<ProviderCategory> ProviderCategories { get; set; } = new List<ProviderCategory>();

    public virtual ICollection<ProviderLiveLocation> ProviderLiveLocations { get; set; } = new List<ProviderLiveLocation>();

    public virtual ICollection<ProviderLocationHistory> ProviderLocationHistories { get; set; } = new List<ProviderLocationHistory>();

    public virtual ICollection<ProviderService> ProviderServices { get; set; } = new List<ProviderService>();

    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    public virtual ICollection<ServiceHistory> ServiceHistories { get; set; } = new List<ServiceHistory>();


    public virtual AppUser? User { get; set; }
}
