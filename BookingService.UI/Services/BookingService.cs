using BookingService.DAL;
using BookingService.Models.Enums;
using BookingService.Models;

namespace BookingService.UI.Services
{
    public class BookingService
    {
        private readonly AppDbContext _context;
        private readonly BookingAuditService _audit;

        public BookingService(AppDbContext context, BookingAuditService audit)
        {
            _context = context;
            _audit = audit;
        }

        public async Task UpdateStatus(int bookingId, BookingStatus newStatus, string changedBy)
        {
            var booking = _context.Bookings.FirstOrDefault(x => x.BookingId == bookingId);

            if (booking == null)
                throw new Exception("Booking not found");

            var oldStatusString = booking.BookingStatus ?? string.Empty;

            // Try parse existing string status to enum; fallback to Pending
            if (!Enum.TryParse<BookingStatus>(oldStatusString.Replace(" ", ""), out var oldStatusEnum))
            {
                oldStatusEnum = BookingStatus.Pending;
            }

            BookingStateMachine.Validate(oldStatusEnum, newStatus);

            booking.BookingStatus = newStatus.ToString();

            // MOVE AUDIT HERE
            _audit.Log(
                bookingId,
                oldStatusEnum,
                newStatus,
                changedBy
            );

            await _context.SaveChangesAsync();
        }
    }
}
