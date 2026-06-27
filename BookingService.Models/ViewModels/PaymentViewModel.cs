using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class PaymentViewModel
    {
        public int PaymentId { get; set; }

        public int BookingId { get; set; }

        public string UserName { get; set; } = null!;

        public decimal? Amount { get; set; }

        public string? PaymentMethod { get; set; }

        public string? PaymentStatus { get; set; }

        public string? TransactionId { get; set; }

        public DateTime? PaymentDate { get; set; }
    }
}
