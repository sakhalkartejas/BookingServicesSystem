using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class ChatMessage
{
    public int MessageId { get; set; }

    public int? SenderId { get; set; }

    public int? ReceiverId { get; set; }

    public int? BookingId { get; set; }

    public string? MessageText { get; set; }

    public DateTime? SentDate { get; set; }

    public bool? IsRead { get; set; }

    public virtual Booking? Booking { get; set; }

    public virtual AppUser? Receiver { get; set; }

    public virtual AppUser? Sender { get; set; }
}
