using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class BookingTimelineStepViewModel
    {
        public string Title { get; set; } = "";
        public string StatusKey { get; set; } = "";
        public bool IsCompleted { get; set; }
        public bool IsActive { get; set; }
    }
}
