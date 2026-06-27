using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class ContactMessage
{
    public int ContactId { get; set; }

    public string? FullName { get; set; }

    public string? Email { get; set; }

    public string? Subject { get; set; }

    public string? Message { get; set; }

    public DateTime? CreatedDate { get; set; }
}
