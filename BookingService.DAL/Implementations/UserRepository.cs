using BookingService.DAL.Interfaces;
using BookingService.Models;

namespace BookingService.DAL.Implementations
{
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _context;

        public UserRepository(AppDbContext context)
        {
            _context = context;
        }

        // REGISTER
        public void RegisterUser(AppUser user)
        {
            _context.AppUsers.Add(user);
            _context.SaveChanges();

            // Create ProviderProfile for Provider role
            if (user.Role == "Provider")
            {
                var providerProfile = new ProviderProfile
                {
                    UserId = user.UserId,
                    IsAvailable = false,
                    IsVerified = false,
                    TotalJobsCompleted = 0
                };

                _context.ProviderProfiles.Add(providerProfile);
                _context.SaveChanges();
            }
        }

        // LOGIN
        public AppUser? ValidateUser(string email, string password)
        {
            return _context.AppUsers
                .FirstOrDefault(x =>
                    x.Email == email &&
                    x.PasswordHash == password &&
                    x.Status == "Active");
        }

        // EMAIL EXISTS
        public bool EmailExists(string email)
        {
            return _context.AppUsers
                .Any(x => x.Email == email);
        }

        // GET USER
        public AppUser? GetUserByEmail(string email)
        {
            return _context.AppUsers
                .FirstOrDefault(x => x.Email == email);
        }

        // UPDATE USER
        public void UpdateUser(AppUser user)
        {
            _context.AppUsers.Update(user);

            _context.SaveChanges();
        }
    }
}