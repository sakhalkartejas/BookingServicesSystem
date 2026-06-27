using System;
using System.Collections.Generic;

namespace BookingService.DAL;

public partial class RevenuePrediction
{
    public int PredictionId { get; set; }

    public string? PredictionMonth { get; set; }

    public decimal? ExpectedRevenue { get; set; }

    public decimal? ActualRevenue { get; set; }

    public DateTime? CreatedDate { get; set; }
}
