using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BookingService.Models;

namespace BookingService.Models.ViewModels
{
    public class UserDashboardViewModel
    {
        public string FullName { get; set; } = "";

        public int TotalBookings { get; set; }

        public int ActiveBookings { get; set; }

        public int PendingPayments { get; set; }

        public List<Category> Categories { get; set; } = new();
    }
}
