using BookingService.Models;
using BookingService.Models.ViewModels;

namespace BookingService.DAL.Interfaces
{
    public interface IUserRepository
    {
        void RegisterUser(AppUser user);

        AppUser? ValidateUser(string email, string password);

        bool EmailExists(string email);

        AppUser? GetUserByEmail(string email);

        void UpdateUser(AppUser user);

    }
}