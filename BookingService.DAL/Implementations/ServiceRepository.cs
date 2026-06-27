using BookingService.DAL.Interfaces;
using BookingService.Models;
using BookingService.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BookingService.DAL.Implementations
{
    public class ServiceRepository : IServiceRepository
    {
        private readonly AppDbContext _context;

        public ServiceRepository(AppDbContext context)
        {
            _context = context;
        }


        public bool AddToWishlist(int userId, int serviceId)
        {
            var exists = _context.Wishlists
                .Any(x =>
                    x.UserId == userId &&
                    x.ServiceId == serviceId);

            if (exists)
                return false;

            var wishlist = new Wishlist
            {
                UserId = userId,
                ServiceId = serviceId,
                AddedDate = DateTime.Now
            };

            _context.Wishlists.Add(wishlist);

            _context.SaveChanges();

            return true;
        }

        public bool RemoveWishlist(int wishlistId, int userId)
        {
            var wishlist = _context.Wishlists
                .FirstOrDefault(x =>
                    x.WishlistId == wishlistId &&
                    x.UserId == userId);

            if (wishlist == null)
                return false;

            _context.Wishlists.Remove(wishlist);

            _context.SaveChanges();

            return true;
        }

        public bool IsInWishlist(int userId, int serviceId)
        {
            return _context.Wishlists.Any(x =>
                x.UserId == userId &&
                x.ServiceId == serviceId);
        }

        public List<WishlistViewModel> GetUserWishlist(int userId)
        {
            return _context.Wishlists
                .Include(x => x.Service!)
                    .ThenInclude(s => s.Category)
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.AddedDate)
                .Select(x => new WishlistViewModel
                {
                    WishlistId = x.WishlistId,

                    ServiceId = x.ServiceId ?? 0,

                    ServiceName = x.Service != null
                        ? x.Service.ServiceName
                        : "",

                    CategoryName = x.Service != null && x.Service.Category != null
                        ? x.Service.Category.CategoryName
                        : "",

                    ServiceImage = x.Service != null
                        ? (x.Service.ServiceImage ?? "")
                        : "",

                    Price = x.Service != null
                        ? (x.Service.Price ?? 0m)
                        : 0m,

                    AddedDate = x.AddedDate
                })
                .ToList();
        }

        public List<ServiceViewModel> GetServicesByCategory(int categoryId)
        {
            return _context.Services
                .Where(x => x.CategoryId == categoryId)
                .Select(x => new ServiceViewModel
                {
                    ServiceId = x.ServiceId,
                    ServiceName = x.ServiceName ?? "",
                    ServiceImage = x.ServiceImage ?? "",
                    Price = x.Price ?? 0,
                    Description = x.Description ?? ""
                })
                .ToList();
        }

        public List<ServiceViewModel> GetAllServices()
        {
            return _context.Services
                .Select(x => new ServiceViewModel
                {
                    ServiceId = x.ServiceId,
                    ServiceName = x.ServiceName,
                    ServiceImage = x.ServiceImage,
                    Price = x.Price,
                    Description = x.Description
                })
                .ToList();
        }

        public BookServiceViewModel? GetServiceById(int serviceId)
        {
            var s = _context.Services
                .FirstOrDefault(x => x.ServiceId == serviceId);

            if (s == null) return null;

            return new BookingService.Models.ViewModels.BookServiceViewModel
            {
                ServiceId = s.ServiceId,
                ServiceName = s.ServiceName ?? string.Empty,
                UnitPrice = s.Price ?? 0m,
                ServiceDate = DateTime.Today
            };
        }
    }

}
