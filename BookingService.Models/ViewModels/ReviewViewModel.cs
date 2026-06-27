using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class ReviewViewModel
    {
        public int ReviewId { get; set; }

        // Existing Admin Fields
        public string UserName { get; set; } = "";

        public string ProviderName { get; set; } = "";

        // make nullable to match underlying data model which uses nullable fields
        public int? Rating { get; set; }

        public string? ReviewText { get; set; }

        public DateTime? ReviewDate { get; set; }

        // Added For User Side
        public int? BookingId { get; set; }

        public int? UserId { get; set; }

        public int? ProviderId { get; set; }


        public string ServiceName { get; set; } = "";
    }
}
