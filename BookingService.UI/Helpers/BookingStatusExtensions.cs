namespace BookingService.Helpers
{
    public static class BookingStatusExtensions
    {
        public static string GetBadgeClass(this string status)
        {
            var normalized = (status ?? "").Replace(" ", "");

            return normalized switch
            {
                "Pending" => "bg-warning",
                "Accepted" => "bg-primary",
                "InProgress" => "bg-info",
                "WaitingForCustomerConfirmation" => "bg-warning text-dark",
                "Completed" => "bg-success",
                "Paid" => "bg-success",
                "Cancelled" => "bg-danger",
                "Rejected" => "bg-dark",
                "Dispute" => "bg-danger",
                _ => "bg-secondary"
            };
        }

        public static string GetDisplayName(this string status)
        {
            var normalized = (status ?? "").Replace(" ", "");

            return normalized switch
            {
                "InProgress" => "In Progress",
                "WaitingForCustomerConfirmation" => "Waiting Confirmation",
                _ => status ?? string.Empty
            };
        }
    }
}
