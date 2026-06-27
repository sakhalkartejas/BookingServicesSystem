using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class WishlistViewModel
    {
        public int WishlistId { get; set; }

        public int ServiceId { get; set; }

        public string ServiceName { get; set; } = "";

        public string CategoryName { get; set; } = "";

        public string ServiceImage { get; set; } = "";

        public decimal? Price { get; set; }

        public DateTime? AddedDate { get; set; }
    }
}
