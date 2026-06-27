using BookingService.Models.ViewModels;

public interface IUserDashboardRepository
{
  AppUser GetUserById(int userId);
  int GetTotalBookings(int userId);
  int GetActiveBookingsCount(int userId);
  int GetPendingPayments(int userId);
  int GetWishlistCount(int userId);
  int GetNotificationCount(int userId);

  // Add this so the controller can call GetDashboard(...)
  DashboardViewModel GetDashboard(int userId);
}