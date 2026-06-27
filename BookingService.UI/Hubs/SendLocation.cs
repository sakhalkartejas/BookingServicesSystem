using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace BookingService.UI.Hubs
{
    public class SendLocationHub : Hub
    {
        public async Task SendLocation(int bookingId, decimal lat, decimal lng, string role)
        {
            await Clients.Group(bookingId.ToString())
                .SendAsync("ReceiveLocation", new
                {
                    lat,
                    lng,
                    role
                });
        }

        public async Task JoinGroup(int bookingId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, bookingId.ToString());
        }

        public async Task LeaveGroup(int bookingId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, bookingId.ToString());
        }
    }
}
