using BookingService.DAL.Interfaces;
using BookingService.Models;
using BookingService.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BookingService.DAL.Implementations
{
    public class UserDashboardRepository : IUserDashboardRepository
    {
        private readonly AppDbContext _context;

        public UserDashboardRepository(AppDbContext context)
        {
            _context = context;
        }

        public UserDashboardViewModel GetDashboard(int userId)
        {
            var user = _context.AppUsers.FirstOrDefault(x => x.UserId == userId);

            var bookings = _context.Bookings
                .Where(x => x.UserId == userId)
                .ToList();

            return new UserDashboardViewModel
            {
                FullName = user?.FullName ?? "",
                TotalBookings = bookings.Count,
                ActiveBookings = bookings.Count(x =>
                    x.BookingStatus == "Accepted" ||
                    x.BookingStatus == "InProgress"),
                PendingPayments = bookings.Count(x =>
                    x.BookingStatus == "ReadyForPayment")
            };
        }

        public AppUser GetUserById(int userId)
        {
            var user = _context.AppUsers
                .FirstOrDefault(x => x.UserId == userId);

            if (user == null)
                throw new Exception("User not found");

            return user;
        }

        public int GetTotalBookings(int userId)
        {
            return _context.Bookings
                .Count(x => x.UserId == userId);
        }

        public int GetActiveBookingsCount(int userId)
        {
            return _context.Bookings
                .Count(x =>
                    x.UserId == userId &&
                    x.BookingStatus == "Active");
        }

        public int GetPendingPayments(int userId)
        {
            return _context.Payments
                .Include(p => p.Booking)
                .Count(p =>
                    p.Booking != null &&
                    p.Booking.UserId == userId &&
                    p.PaymentStatus == "Pending");
        }

        public int GetWishlistCount(int userId)
        {
            return _context.Wishlists
                .Count(x => x.UserId == userId);
        }

        public int GetNotificationCount(int userId)
        {
            return _context.Notifies
                .Count(x => x.UserId == userId && x.IsRead == false);
        }
    }
}