using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.Models
{
    public class UserLiveLocation
    {
        public int LocationId { get; set; }

        public int? UserId { get; set; }

        public decimal? Latitude { get; set; }

        public decimal? Longitude { get; set; }

        public DateTime? UpdatedTime { get; set; }

        public virtual AppUser? User { get; set; }

    }
}
