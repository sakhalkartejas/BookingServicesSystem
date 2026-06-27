using BookingService.Models;
using BookingService.DAL;
using BookingService.Models.Enums;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace BookingService.UI.Services
{
    public class BookingAuditService
    {
        private readonly AppDbContext _context;

        public BookingAuditService(AppDbContext context)
        {
            _context = context;
        }

        public void Log(int bookingId, BookingStatus? fromStatus, BookingStatus? toStatus, string changedBy, string additionalInfo = "")
        {
            var audit = new BookingAudit
            {
                BookingId = bookingId,
                FromStatus = fromStatus?.ToString() ?? string.Empty,
                ToStatus = toStatus?.ToString() ?? string.Empty,
                ChangedBy = changedBy,
                ChangedAt = DateTime.UtcNow
            };
            // Try to persist audit immediately. If the BookingAudits table does not exist
            // (e.g., DB schema not migrated), avoid leaving the entity tracked so it
            // causes a failure later when other SaveChanges is called.
            try
            {
                _context.BookingAudits.Add(audit);
                _context.SaveChanges();
            }
            catch (DbUpdateException ex)
            {
                // Detach the audit entity so it won't be attempted again on outer SaveChanges
                try
                {
                    var entry = _context.Entry(audit);
                    if (entry != null)
                        entry.State = EntityState.Detached;
                }
                catch { }

                // Log for diagnostics but do not crash the flow (audit is non-critical)
                Debug.WriteLine($"BookingAudit not saved: {ex.Message}");
            }
        }
    }
}
