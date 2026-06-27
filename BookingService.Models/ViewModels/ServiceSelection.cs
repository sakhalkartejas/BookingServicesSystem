using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.ViewModels
{
    public class ServiceSelection
    {
        public int ServiceId { get; set; }
        public string Name { get; set; } = "";
        public bool IsActive { get; set; }
    }
}
