using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class ChatInboxViewModel
    {
        public int? BookingId { get; set; }
        public string? LastMessage { get; set; }
        public DateTime? LastTime { get; set; }
        public int UnreadCount { get; set; }

    }
}
