using BookingService.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
        public class BookingViewModel
        {
            public int BookingId { get; set; }

            public string UserName { get; set; } = null!;

            public string ProviderName { get; set; } = null!;

            public string ServiceName { get; set; } = null!;

            public DateTime? ServiceDate { get; set; }

            public string? ServiceTime { get; set; }

            public decimal? TotalAmount { get; set; }

            public string BookingStatus { get; set; } = string.Empty;

            public string PaymentStatus { get; set; } = null!;
        }
}


