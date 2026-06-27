using BookingService.Models.Enums;

namespace BookingService.UI.Services
{
    public static class BookingStateMachine
    {
        private static readonly Dictionary<BookingStatus, HashSet<BookingStatus>> AllowedTransitions = new()
        {
            [BookingStatus.Pending] = new()
            {
                BookingStatus.Accepted,
                BookingStatus.Rejected,
                BookingStatus.Cancelled
            },

            [BookingStatus.Accepted] = new()
            {
                BookingStatus.InProgress,
                BookingStatus.Cancelled
            },

            [BookingStatus.InProgress] = new()
            {
                BookingStatus.WaitingForCustomerConfirmation,
                BookingStatus.Cancelled
            },

            [BookingStatus.WaitingForCustomerConfirmation] = new()
            {
                BookingStatus.Completed,
                BookingStatus.Dispute
            },

            [BookingStatus.Completed] = new()
            {
                BookingStatus.Paid
            },

            [BookingStatus.Paid] = new HashSet<BookingStatus>(),
            [BookingStatus.Cancelled] = new HashSet<BookingStatus>(),
            [BookingStatus.Rejected] = new HashSet<BookingStatus>(),
            [BookingStatus.Dispute] = new HashSet<BookingStatus>()
        };

        // CORE VALIDATION
        public static bool CanTransition(BookingStatus from, BookingStatus to)
        {
            return AllowedTransitions.TryGetValue(from, out var allowed)
                   && allowed.Contains(to);
        }

        // STRICT VALIDATION
        public static void Validate(BookingStatus from, BookingStatus to)
        {
            if (!CanTransition(from, to))
            {
                throw new InvalidOperationException(
                    $"❌ Invalid transition: {from} → {to}"
                );
            }
        }

        // OPTIONAL: Get next valid states (VERY USEFUL FOR UI)
        public static List<BookingStatus> GetNextStates(BookingStatus current)
        {
            return AllowedTransitions.ContainsKey(current)
                ? AllowedTransitions[current].ToList()
                : new List<BookingStatus>();
        }
    }
}