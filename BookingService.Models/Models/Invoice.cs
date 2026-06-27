using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class Invoice
{
    public int InvoiceId { get; set; }

    public int? BookingId { get; set; }

    public DateTime? InvoiceDate { get; set; }

    public decimal? TotalAmount { get; set; }

    public decimal? TaxAmount { get; set; }

    public decimal? FinalAmount { get; set; }

    public virtual Booking? Booking { get; set; }
}
