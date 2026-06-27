using System.Collections.Generic;

namespace BookingService.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }

        public int TotalProviders { get; set; }

        public int TotalBookings { get; set; }

        public decimal TotalRevenue { get; set; }

        public int TotalComplaints { get; set; }

        public int FraudAlerts { get; set; }

        public int PendingComplaints { get; set; }

        public List<BookingViewModel>? RecentBookings { get; set; }
    }
}