using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class ProviderAttendance
{
    public int AttendanceId { get; set; }

    public int? ProviderId { get; set; }

    public DateOnly? AttendanceDate { get; set; }

    public DateTime? CheckInTime { get; set; }

    public DateTime? CheckOutTime { get; set; }

    public string? Status { get; set; }

    public virtual ProviderProfile? Provider { get; set; }
}
