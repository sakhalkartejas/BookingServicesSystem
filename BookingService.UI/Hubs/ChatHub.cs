using BookingService.DAL;
using Microsoft.AspNetCore.SignalR;

namespace BookingService.UI.Hubs
{
    public class ChatHub : Hub
    {
        private readonly AppDbContext _context;
        private readonly BookingService.UI.Services.NotificationService _notificationService;

        public ChatHub(AppDbContext context, BookingService.UI.Services.NotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        public async Task SendMessage(int bookingId, int senderId, int receiverId, string message)
        {

            // Normalize receiverId: client may send a provider.ProfileId instead of the AppUser.UserId.
            int actualReceiverId = receiverId;

            bool receiverExists = _context.AppUsers.Any(u => u.UserId == actualReceiverId);
            if (!receiverExists)
            {
                var prov = _context.ProviderProfiles.FirstOrDefault(p => p.ProviderId == receiverId);
                if (prov != null && prov.UserId.HasValue)
                {
                    actualReceiverId = prov.UserId.Value;
                    receiverExists = _context.AppUsers.Any(u => u.UserId == actualReceiverId);
                }
            }

            if (!receiverExists)
            {
                // If receiver cannot be resolved to an AppUser, do not attempt to save or notify.
                return;
            }

            // 1. SAVE TO DATABASE
            var chat = new ChatMessage
            {
                BookingId = bookingId,
                SenderId = senderId,
                ReceiverId = actualReceiverId,
                MessageText = message,
                SentDate = DateTime.Now,
                IsRead = false
            };

            _context.ChatMessages.Add(chat);
            await _context.SaveChangesAsync();

            var payload = new
            {
                bookingId,
                senderId,
                receiverId,
                messageText = message,
                time = DateTime.Now.ToString("hh:mm tt")
            };

            // 2. SEND TO RECEIVER (REAL-TIME)
            await Clients.User(actualReceiverId.ToString())
                .SendAsync("ReceiveMessage", payload);

            // 3. Do not send back to sender — sender already appends locally to avoid duplicate messages
            // NOTE: Do NOT send the same message back to the sender from the server.
            // The sender UI appends the message locally to avoid duplicate display and
            // reduce round-trip latency. Sending an echo from the server caused the
            // same message to appear twice in the sender's chat view.

            // 4. Add notification for receiver
            try
            {
                // Send a lightweight notification to the receiver about a new chat message
                // Use NotificationService to persist and push via NotificationHub
                await _notificationService.SendAsync(receiverId, $"🔔 New chat message (Booking #{bookingId})");

                // Also create a notification for the sender so both sides have a record
                await _notificationService.SendAsync(senderId, $"✔️ Message sent (Booking #{bookingId})");
            }
            catch
            {
                // swallow notification errors to avoid breaking chat
            }
        }
    }
}