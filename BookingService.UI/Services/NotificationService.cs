using System;
using System.Threading.Tasks;
using BookingService.DAL;
using Microsoft.AspNetCore.SignalR;
using BookingService.UI.Hubs;

namespace BookingService.UI.Services
{
    public class NotificationService
    {
        private readonly AppDbContext _context;
        private readonly IHubContext<NotificationHub> _hub;

        public NotificationService(AppDbContext context, IHubContext<NotificationHub> hub)
        {
            _context = context;
            _hub = hub;
        }

        public async Task SendAsync(int userId, string message)
        {
            // Validate userId and user existence to avoid FK violations
            if (userId <= 0)
                return;

            var userExists = _context.AppUsers.Any(u => u.UserId == userId);
            if (!userExists)
                return;

            var notification = new Notify
            {
                UserId = userId,
                NotificationText = message,
                NotificationDate = DateTime.Now,
                IsRead = false
            };

            _context.Notifies.Add(notification);
            await _context.SaveChangesAsync();

            // REAL-TIME PUSH
            await _hub.Clients.User(userId.ToString())
                .SendAsync("ReceiveNotification", new
                {
                    text = message,
                    date = DateTime.Now.ToString("dd MMM yyyy HH:mm")
                });
        }
    }
}
