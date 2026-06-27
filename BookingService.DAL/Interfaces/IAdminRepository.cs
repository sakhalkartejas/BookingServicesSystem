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
    public interface IAdminRepository
    {
        AdminDashboardViewModel GetDashboardData();

        // -- Users -- //

        List<UserViewModel> GetAllUsers();

        AppUser? GetUserById(int id);

        void UpdateUser(AppUser user);


        // -- Service Providers -- //

        List<ProviderViewModel> GetAllProviders();

        ProviderProfile? GetProviderById(int id);

        void UpdateProvider(ProviderProfile provider);


        // -- Bookings -- //
        List<BookingViewModel> GetAllBookings();

        BookingViewModel? GetBookingById(int id);

        void CancelBooking(int id);

        // -- Payments -- //
        List<PaymentViewModel> GetAllPayments();

        

        // -- Revirews -- //
        List<ReviewViewModel> GetAllReviews();

        List<ComplaintViewModel> GetAllComplaints();

        int GetUnreadNotificationCount();

        List<CouponViewModel> GetAllCoupons();

        ReportViewModel GetReportsData();

        List<FraudViewModel> GetAllFrauds();

        // -- Categories -- //
        List<CategoryViewModel> GetAllCategories();

        void AddCategory(Category category);

        Category? GetCategoryById(int id);

        void UpdateCategory(Category category);

        void DeleteCategory(int id);

        List<Category> GetCategories();

        // -- Services -- //
        List<ServiceViewModel> GetAllServices();

        void AddService(Service service);

        Service? GetServiceById(int id);

        void UpdateService(Service service);

        void DeleteService(int id);

        
    }

}
