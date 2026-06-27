using BookingService.Models;
using BookingService.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.DAL.Interfaces
{
    public interface IUserDashboardRepository
    {
        UserDashboardViewModel GetDashboard(int userId);
        AppUser GetUserById(int userId);

        int GetTotalBookings(int userId);

        int GetActiveBookingsCount(int userId);

        int GetPendingPayments(int userId);

        int GetWishlistCount(int userId);

        int GetNotificationCount(int userId);
    }
}
