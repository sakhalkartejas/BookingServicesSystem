using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class FraudViewModel
    {
        public int FraudId { get; set; }

        public string UserName { get; set; } = null!;

        public string? FraudType { get; set; }

        public string? RiskLevel { get; set; }

        public string? Description { get; set; }

        public string? Status { get; set; }

        public DateTime? DetectedDate { get; set; }
    }
}
