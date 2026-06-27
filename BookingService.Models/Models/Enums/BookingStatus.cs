using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.Models.Enums
{
    public enum BookingStatus
    {
        Pending = 0,
        Accepted = 1,
        InProgress = 2,
        WaitingForCustomerConfirmation = 3,
        Completed = 4,
        Paid = 5,
        Cancelled = 6,
        Rejected = 7,
        Dispute = 8
    }
}
