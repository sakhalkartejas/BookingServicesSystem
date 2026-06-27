using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class ProviderDashboardViewModel
    {
        // Provider Info
        public string ProviderName { get; set; } = string.Empty;

        public string? ProfileImage { get; set; }

        public bool IsAvailable { get; set; }

        public string Status { get; set; } = "Offline";

        public decimal? AverageRating { get; set; }

        // Dashboard Cards
        public int TotalBookings { get; set; }

        public int PendingBookings { get; set; }

        public int CompletedBookings { get; set; }

        public int CancelledBookings { get; set; }

        public decimal TotalEarnings { get; set; }

        public decimal TodayEarnings { get; set; }
    }
}
