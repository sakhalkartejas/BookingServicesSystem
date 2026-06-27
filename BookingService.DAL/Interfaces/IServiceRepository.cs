using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BookingService.Models.ViewModels;

namespace BookingService.DAL.Interfaces
{
    public interface IServiceRepository
    {
        List<ServiceViewModel> GetAllServices();

        List<ServiceViewModel> GetServicesByCategory(int categoryId);

        // Return service details for booking (nullable if not found)
        BookingService.Models.ViewModels.BookServiceViewModel? GetServiceById(int serviceId);

        bool AddToWishlist(int userId, int serviceId);

        bool RemoveWishlist(int wishlistId, int userId);

        bool IsInWishlist(int userId, int serviceId);

        List<WishlistViewModel> GetUserWishlist(int userId);
    }
}
