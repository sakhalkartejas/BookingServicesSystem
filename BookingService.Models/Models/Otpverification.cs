using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class Otpverification
{
    public int Otpid { get; set; }

    public int? UserId { get; set; }

    public string? Otpcode { get; set; }

    public DateTime? ExpiryTime { get; set; }

    public bool? IsVerified { get; set; }

    public DateTime? CreatedDate { get; set; }

    public virtual AppUser? User { get; set; }
}
