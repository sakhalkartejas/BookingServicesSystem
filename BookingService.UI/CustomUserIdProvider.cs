using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace BookingService.UI
{
    // Maps SignalR user identifier to the NameIdentifier claim (user id)
    public class CustomUserIdProvider : IUserIdProvider
    {
        public string? GetUserId(HubConnectionContext connection)
        {
            if (connection == null) return null;

            var nameId = connection.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(nameId))
                nameId = connection.User?.Identity?.Name;

            return nameId;
        }
    }
}
