using Microsoft.AspNetCore.Http;

namespace BookingService.UI.Helpers
{
    public static class SessionHelper
    {
        public static int? GetUserId(HttpContext context)
        {
            return context?.Session?.GetInt32("UserId");
        }

        public static string GetRole(HttpContext context)
        {
            return context?.Session?.GetString("Role") ?? string.Empty;
        }

        public static string GetName(HttpContext context)
        {
            return context?.Session?.GetString("Name") ?? string.Empty;
        }

        public static bool IsUserLoggedIn(HttpContext context)
        {
            return context?.Session?.GetInt32("UserId") != null;
        }

        public static bool IsUserRole(HttpContext context, string role)
        {
            return string.Equals(GetRole(context), role, StringComparison.OrdinalIgnoreCase);
        }
    }
}