using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using BookingService.Models.Enums;

namespace BookingService.DAL;

public partial class Booking
{
    public int BookingId { get; set; }

    public int? UserId { get; set; }

    public int? ProviderId { get; set; }

    public int? ServiceId { get; set; }

    public DateTime? BookingDate { get; set; }

    public DateTime? ServiceDate { get; set; }

    public string? ServiceTime { get; set; }

    public string? BookingAddress { get; set; }

    public decimal? TotalAmount { get; set; }

    public string? BookingStatus { get; set; }

    [NotMapped]
    public BookingStatus? BookingStatusEnum
    {
        get
        {
            if (string.IsNullOrWhiteSpace(BookingStatus)) return null;
            if (Enum.TryParse<BookingStatus>(BookingStatus.Replace(" ", ""), out var s))
                return s;
            return null;
        }
        set
        {
            BookingStatus = value?.ToString();
        }
    }

    public int? CouponId { get; set; }

    public string? Otpcode { get; set; }

    public bool? IsOtpverified { get; set; }

    public virtual ICollection<BookingHistory> BookingHistories { get; set; } = new List<BookingHistory>();

    public virtual ICollection<ChatMessage> ChatMessages { get; set; } = new List<ChatMessage>();

    public virtual ICollection<Complaint> Complaints { get; set; } = new List<Complaint>();

    public virtual ICollection<FraudDetection> FraudDetections { get; set; } = new List<FraudDetection>();

    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public virtual ProviderProfile? Provider { get; set; }

    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    public virtual Service? Service { get; set; }

    public virtual ICollection<ServiceHistory> ServiceHistories { get; set; } = new List<ServiceHistory>();

    public virtual AppUser? User { get; set; }

}
