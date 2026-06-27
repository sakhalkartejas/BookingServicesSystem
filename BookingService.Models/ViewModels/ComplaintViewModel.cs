using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class ComplaintViewModel
    {
        public int ComplaintId { get; set; }

        public int? BookingId { get; set; }

        public string UserName { get; set; } = null!;

        public string? ComplaintText { get; set; }

        public string? ComplaintStatus { get; set; }

        public DateTime? ComplaintDate { get; set; }
    }
}
