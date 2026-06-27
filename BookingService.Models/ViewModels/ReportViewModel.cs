using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class ReportViewModel
    {
        public int TotalBookings { get; set; }

        public int TotalUsers { get; set; }

        public int TotalProviders { get; set; }

        public decimal TotalRevenue { get; set; }

        public int PendingComplaints { get; set; }

        public int FraudAlerts { get; set; }

        public List<string>? Months { get; set; }

        public List<decimal>? RevenueData { get; set; }

        public List<int>? BookingData { get; set; }
    }
}
