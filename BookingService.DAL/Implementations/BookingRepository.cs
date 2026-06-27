using BookingService.DAL.Interfaces;
using BookingService.Models;
using BookingService.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace BookingService.DAL.Implementations
{
    public class BookingRepository : IBookingRepository
    {
        private readonly AppDbContext _context;

        public BookingRepository(AppDbContext context)
        {
            _context = context;
        }

        // ================= DASHBOARD =================
        public UserDashboardViewModel GetDashboard(int userId)
        {
            var user = _context.AppUsers.FirstOrDefault(x => x.UserId == userId);

            var bookings = _context.Bookings
                .Where(x => x.UserId == userId)
                .ToList();

            return new UserDashboardViewModel
            {
                FullName = user?.FullName ?? "",
                TotalBookings = bookings.Count,
                ActiveBookings = bookings.Count(x =>
                    x.BookingStatus == "Accepted" ||
                    x.BookingStatus == "InProgress"),

                PendingPayments = bookings.Count(x =>
                    x.BookingStatus == "ReadyForPayment")
            };
        }

        // ================= CREATE BOOKING =================
        public int CreateBooking(int userId, BookServiceViewModel model)
        {
            // Validate required fields
            if (model.ServiceDate == default(DateTime))
            {
                throw new ArgumentException("Service date is required.");
            }

            if (string.IsNullOrWhiteSpace(model.ServiceTime))
            {
                throw new ArgumentException("Service time is required.");
            }

            if (string.IsNullOrWhiteSpace(model.Address))
            {
                throw new ArgumentException("Service address is required.");
            }

            // Ensure ServiceDate has a valid time component (set to start of day)
            var serviceDate = model.ServiceDate.Date;

            // Check if date is not in the past
            if (serviceDate < DateTime.Today)
            {
                throw new ArgumentException("Service date must be today or in the future.");
            }

            // Recalculate authoritative final amount on server to avoid trusting client values
            var service = _context.Services.FirstOrDefault(s => s.ServiceId == model.ServiceId);
            // prefer authoritative DB price, fall back to posted UnitPrice if DB price missing
            decimal unitPrice = service?.Price ?? 0m;
            if (unitPrice <= 0 && model.UnitPrice > 0)
            {
                unitPrice = model.UnitPrice;
            }
            int qty = model.Quantity <= 0 ? 1 : model.Quantity;
            var subtotal = unitPrice * qty;

            decimal discount = 0m;
            if (model.CouponId.HasValue)
            {
                var coupon = _context.CouponMasters.FirstOrDefault(c => c.CouponId == model.CouponId.Value && c.IsActive == true && c.ExpiryDate >= DateTime.Now);
                if (coupon != null && coupon.DiscountPercent.HasValue)
                {
                    discount = subtotal * coupon.DiscountPercent.Value / 100m;
                }
            }

            var finalAmount = subtotal - discount;

            var booking = new Booking
            {
                UserId = userId,
                ServiceId = model.ServiceId,
                BookingDate = DateTime.Now,
                ServiceDate = serviceDate,
                ServiceTime = model.ServiceTime.Trim(),
                BookingAddress = model.Address.Trim(),
                TotalAmount = Math.Round(finalAmount, 2),
                CouponId = model.CouponId,
                BookingStatus = "Pending",
                IsOtpverified = false
            };

            _context.Bookings.Add(booking);
            _context.SaveChanges();

            return booking.BookingId;
        }

        // ================= OTP =================
        public string CreateBookingOtp(int userId)
        {
            var old = _context.Otpverifications
                .Where(x => x.UserId == userId && x.IsVerified == false)
                .ToList();

            _context.Otpverifications.RemoveRange(old);

            var otp = new Random().Next(1000, 9999).ToString();

            var entity = new Otpverification
            {
                UserId = userId,
                Otpcode = otp,
                CreatedDate = DateTime.Now,
                ExpiryTime = DateTime.Now.AddMinutes(5),
                IsVerified = false
            };

            _context.Otpverifications.Add(entity);
            _context.SaveChanges();

            return otp;
        }

        public bool VerifyBookingOtp(int userId, string otp)
        {
            var record = _context.Otpverifications
               .Where(x => x.UserId == userId && x.IsVerified == false)
                .OrderByDescending(x => x.CreatedDate)
                .FirstOrDefault();

            if (record == null || record.ExpiryTime < DateTime.Now)
                return false;

            if (record.Otpcode != otp)
                return false;

            record.IsVerified = true;

            var booking = _context.Bookings
                .Where(x => x.UserId == userId && x.BookingStatus == "Pending")
                .OrderByDescending(x => x.BookingDate)
                .FirstOrDefault();

            if (booking != null)
            {
                booking.IsOtpverified = true;
                booking.BookingStatus = "Confirmed";
            }

            _context.SaveChanges();
            return true;
        }

        public void ResendBookingOtp(int userId)
        {
            CreateBookingOtp(userId);
        }

        public Otpverification? GetLatestBookingOtp(int userId)
        {
            return _context.Otpverifications
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedDate)
                .FirstOrDefault();
        }

        // ================= BOOKING FLOW =================
        public void SendToProviders(int bookingId)
            => UpdateStatus(bookingId, "SentToProviders");

        public void ProviderAccepted(int bookingId, int providerId)
        {
            var booking = _context.Bookings.FirstOrDefault(x => x.BookingId == bookingId);
            if (booking == null) return;

            booking.ProviderId = providerId;
            booking.BookingStatus = "Accepted";
            _context.SaveChanges();
        }

        public void StartInProgress(int bookingId)
            => UpdateStatus(bookingId, "InProgress");

        public void ProviderNearUser(int bookingId)
            => UpdateStatus(bookingId, "ProviderNear");

        // FIXED VERSION (no overload confusion)
        public void MarkServiceCompleted(int bookingId, int providerId)
        {
            var booking = _context.Bookings.FirstOrDefault(x => x.BookingId == bookingId);
            if (booking == null) return;

            if (providerId > 0)
                booking.ProviderId = providerId;

            booking.BookingStatus = "ServiceCompleted";
            _context.SaveChanges();
        }

        // ================= USER CONFIRMATION =================
        public void ConfirmServiceByUser(int bookingId, int userId, bool isConfirmed)
        {
            var booking = _context.Bookings
                .FirstOrDefault(x => x.BookingId == bookingId && x.UserId == userId);

            if (booking == null) return;

            booking.BookingStatus = isConfirmed
                ? "ServiceConfirmedByUser"
                : "Disputed";

            _context.SaveChanges();
        }

        // ================= PAYMENT =================
        public PayNowViewModel? GetPaymentDetails(int bookingId)
        {
            var booking = _context.Bookings
                .Include(x => x.Service)
                .FirstOrDefault(x => x.BookingId == bookingId);

            if (booking == null) return null;

            return new PayNowViewModel
            {
                BookingId = booking.BookingId,
                ServiceName = booking.Service?.ServiceName ?? "",
                ProviderName = "Provider",
                ServiceDate = booking.ServiceDate,
                ServiceTime = booking.ServiceTime ?? string.Empty,
                Address = booking.BookingAddress ?? string.Empty,
                Amount = booking.TotalAmount
            };
        }

        public bool CompletePayment(int bookingId, string method)
        {
            var booking = _context.Bookings.FirstOrDefault(x => x.BookingId == bookingId);
            if (booking == null) return false;

            booking.BookingStatus = "Paid";
            _context.SaveChanges();

            return true;
        }

        // ================= USER FEATURES =================
        public List<UserBookingViewModel> GetUserBookings(int userId)
        {

            return _context.Bookings
                 .Where(x => x.UserId == userId)
                 .Include(x => x.Service)
                 .Include(x => x.Provider!)
                 .ThenInclude(p => p.User)
                .Select(x => new UserBookingViewModel
                {
                    BookingId = x.BookingId,
                    ServiceName = x.Service != null ? x.Service.ServiceName ?? string.Empty : string.Empty,
                    CategoryName = (x.Service != null && x.Service.Category != null) ? x.Service.Category.CategoryName ?? string.Empty : string.Empty,
                    ProviderName = (x.Provider != null && x.Provider.User != null) ? x.Provider.User.FullName : "Not Assigned",
                    BookingDate = x.BookingDate,
                    ServiceDate = x.ServiceDate,
                    ServiceTime = x.ServiceTime ?? "",
                    BookingAddress = x.BookingAddress ?? "",
                    TotalAmount = x.TotalAmount ?? 0,
                    BookingStatus = x.BookingStatus ?? "",
                    IsOtpVerified = x.IsOtpverified ?? false,
                    AppliedCouponCode = x.CouponId.HasValue ? _context.CouponMasters.Where(c => c.CouponId == x.CouponId).Select(c => c.CouponCode).FirstOrDefault() : null,
                    DiscountPercent = x.CouponId.HasValue ? _context.CouponMasters.Where(c => c.CouponId == x.CouponId).Select(c => c.DiscountPercent).FirstOrDefault() : null,

                    // Review related flags - use explicit subqueries to avoid projection translation issues
                    HasReview = _context.Reviews.Any(r => r.BookingId == x.BookingId && r.UserId == userId),
                    CanGiveReview = (
                        (
                            (x.BookingStatus == "Paid" || x.BookingStatus == "Completed")
                            || _context.Payments.Any(p => p.BookingId == x.BookingId && p.PaymentStatus == "Paid")
                        )
                        && !_context.Reviews.Any(r => r.BookingId == x.BookingId && r.UserId == userId)
                    )
                })

                .ToList();
        }

        public BookingDetailsViewModel? GetBookingDetails(int bookingId, int userId)
        {
            // Suppress possible null dereference warnings for EF query projection

            var b = _context.Bookings
                .Include(x => x.Service)
                .Include(x => x.Provider!)
                    .ThenInclude(p => p.User)
                .Include(x => x.BookingHistories)
                .Include(x => x.Payments)
                .FirstOrDefault(x => x.BookingId == bookingId && x.UserId == userId);


            if (b == null) return null;

            var payment = b.Payments?
                .OrderByDescending(x => x.PaymentId)
                .FirstOrDefault();

            // Load histories explicitly
            var histories = _context.BookingHistories
                .Where(h => h.BookingId == b.BookingId)
                .OrderByDescending(h => h.UpdatedDate)
                .Select(h => new BookingHistoryItemViewModel
                {
                    Status = h.Status,
                    UpdatedDate = h.UpdatedDate,
                    Remarks = h.Remarks
                })
                .ToList();

            if (histories.Count == 0)
            {
                histories.Add(new BookingHistoryItemViewModel
                {
                    Status = b.BookingStatus ?? "Created",
                    UpdatedDate = b.BookingDate ?? DateTime.Now,
                    Remarks = "Booking created"
                });
            }

            return new BookingDetailsViewModel
            {
                BookingId = b.BookingId,

                // SERVICE
                ServiceName = b.Service?.ServiceName ?? "N/A",
                ServiceImage = b.Service?.ServiceImage ?? "",

                // PROVIDER
                ProviderName = b.Provider?.User?.FullName ?? "Not Assigned",
                ProviderPhone = b.Provider?.User?.PhoneNumber ?? "N/A",

                // BOOKING INFO
                BookingDate = b.BookingDate,
                ServiceDate = b.ServiceDate,
                ServiceTime = b.ServiceTime ?? "",
                BookingAddress = b.BookingAddress ?? "",
                TotalAmount = b.TotalAmount ?? 0,
                AppliedCouponCode = b.CouponId.HasValue ? _context.CouponMasters.Where(c => c.CouponId == b.CouponId).Select(c => c.CouponCode).FirstOrDefault() : null,
                DiscountPercent = b.CouponId.HasValue ? _context.CouponMasters.Where(c => c.CouponId == b.CouponId).Select(c => c.DiscountPercent).FirstOrDefault() : null,
                // DiscountAmount not persisted; show percent only to avoid incorrect calculation
                DiscountAmount = null,

                BookingStatus = b.BookingStatus ?? "", 
                IsOtpVerified = b.IsOtpverified ?? false,

                // PAYMENT
                PaymentStatus = payment?.PaymentStatus ?? "Pending",
                TransactionId = payment?.TransactionId ?? "N/A",
                // HISTORY - use the histories collected above
                History = histories
            };
        }

        public bool CancelBooking(int bookingId, int userId)
        {
            var b = _context.Bookings
                .FirstOrDefault(x => x.BookingId == bookingId && x.UserId == userId);

            if (b == null) return false;

            b.BookingStatus = "Cancelled";
            _context.SaveChanges();

            return true;
        }

        public List<UserPaymentViewModel> GetUserPayments(int userId)
        {
            // Suppress possible null dereference warnings from projection into view models.
            // EF will materialize navigation properties due to the Include/ThenInclude calls above.
#pragma warning disable CS8602
            return _context.Bookings
                .Where(x => x.UserId == userId)
                .Include(x => x.Service)
                .Include(x => x.Provider)
                    .ThenInclude(p => p.User)
                .Include(x => x.Payments)
                .SelectMany(
                    x => x.Payments.DefaultIfEmpty(),
                    (booking, payment) => new UserPaymentViewModel
                    {
                        PaymentId = payment != null ? payment.PaymentId : 0,
                        BookingId = booking.BookingId,
                        ServiceName = booking.Service != null ? booking.Service.ServiceName ?? string.Empty : string.Empty,
                        ProviderName = (booking.Provider != null && booking.Provider.User != null) ? booking.Provider.User.FullName : "Not Assigned",
                        Amount = payment != null ? payment.Amount : booking.TotalAmount,
                        PaymentMethod = payment != null && !string.IsNullOrEmpty(payment.PaymentMethod) 
                            ? payment.PaymentMethod 
                            : "",
                        PaymentStatus = payment != null && !string.IsNullOrEmpty(payment.PaymentStatus) 
                            ? payment.PaymentStatus 
                            : "Pending",
                        TransactionId = payment != null && !string.IsNullOrEmpty(payment.TransactionId) 
                            ? payment.TransactionId 
                            : "",
                        PaymentDate = payment != null ? payment.PaymentDate : null
                    }
                )
#pragma warning restore CS8602
                .ToList();
        }

        public ReviewViewModel? GetReviewBooking(int bookingId, int userId)
        {
            // Return null when booking not found or does not belong to user
            var b = _context.Bookings
                .Include(x => x.Service)
                .Include(x => x.Provider!)
                    .ThenInclude(p => p.User)
                .FirstOrDefault(x => x.BookingId == bookingId && x.UserId == userId);

            if (b == null) return null;

            // Enforce stricter eligibility: only allow review when booking status indicates Paid/Completed
            // or there is a payment record with PaymentStatus == "Paid".
            var hasPaidPayment = _context.Payments.Any(p => p.BookingId == b.BookingId &&
                                                            !string.IsNullOrWhiteSpace(p.PaymentStatus) &&
                                                            p.PaymentStatus.ToLower() == "paid");

            var status = (b.BookingStatus ?? string.Empty).ToLowerInvariant();

            // Consider booking eligible when status contains keywords indicating completion or payment,
            // or when there is a paid payment record. Use substring checks to be tolerant of spacing/variants.
            bool statusIsEligible = status.Contains("paid") || status.Contains("complete") || status.Contains("confirmed") || status.Contains("servicecompleted") || status.Contains("serviceconfirmed");

            if (!statusIsEligible && !hasPaidPayment)
            {
                return null;
            }

            return new ReviewViewModel
            {
                BookingId = b.BookingId,
                UserId = b.UserId,
                ProviderId = b.ProviderId,
                ServiceName = b.Service?.ServiceName ?? "",
                ProviderName = b.Provider?.User?.FullName ?? "",
                ReviewDate = null,
                Rating = null,
                ReviewText = string.Empty
            };
        }

        public bool AddReview(ReviewViewModel model)
        {
            if (model == null) return false;

            if (!model.BookingId.HasValue || !model.UserId.HasValue)
                return false;

            // Prevent duplicate reviews for same booking by same user
            if (HasReview(model.BookingId.Value, model.UserId.Value))
                return false;

            if (!model.Rating.HasValue)
                return false;

            var review = new Review
            {
                BookingId = model.BookingId,
                UserId = model.UserId,
                ProviderId = model.ProviderId,
                Rating = model.Rating.Value,
                ReviewText = model.ReviewText,
                ReviewDate = DateTime.Now
            };

            _context.Reviews.Add(review);
            _context.SaveChanges();

            return true;
        }

        public bool HasReview(int bookingId, int userId)
        {
            return _context.Reviews.Any(r => r.BookingId == bookingId && r.UserId == userId);
        }

        public List<ReviewViewModel> GetUserReviews(int userId)
        {
            // Load reviews for the user including related booking/service/provider info
            var reviews = _context.Reviews
                .Where(r => r.UserId == userId)
                .Include(r => r.Booking!)
                    .ThenInclude(b => b.Service)
                .Include(r => r.Provider!)
                    .ThenInclude(p => p.User)
                .Include(r => r.User)
                .OrderByDescending(r => r.ReviewDate)
                .ToList();

            return reviews.Select(r => new ReviewViewModel
            {
                ReviewId = r.ReviewId,
                BookingId = r.BookingId,
                UserId = r.UserId,
                ProviderId = r.ProviderId,
                Rating = r.Rating,
                ReviewText = r.ReviewText,
                ReviewDate = r.ReviewDate,
                ServiceName = r.Booking?.Service?.ServiceName ?? string.Empty,
                ProviderName = r.Provider?.User?.FullName ?? r.Booking?.Provider?.User?.FullName ?? string.Empty,
                UserName = r.User?.FullName ?? string.Empty
            })
            .ToList();
        }

        // ================= HELPER =================
        private void UpdateStatus(int bookingId, string status)
        {
            var booking = _context.Bookings.FirstOrDefault(x => x.BookingId == bookingId);
            if (booking == null) return;

            booking.BookingStatus = status;
            _context.SaveChanges();
        }

        public ProviderBookingDetailsViewModel? GetProviderBookingDetails(int bookingId)
        {
            var booking = _context.Bookings
                .Where(b => b.BookingId == bookingId)
                .Select(b => new
                {
                    b.BookingId,
                    CustomerName = b.User != null ? b.User.FullName ?? string.Empty : string.Empty,
                    CustomerPhone = b.User != null ? b.User.PhoneNumber ?? string.Empty : string.Empty,
                    ServiceName = b.Service != null ? b.Service.ServiceName ?? string.Empty : string.Empty,
                    BookingAddress = b.BookingAddress ?? string.Empty,
                    ServiceDate = b.ServiceDate,
                    ServiceTime = b.ServiceTime ?? string.Empty,
                    Amount = b.TotalAmount,
                    BookingStatus = b.BookingStatus ?? string.Empty,
                    PaymentStatus = b.Payments
                        .OrderByDescending(p => p.PaymentId)
                        .Select(p => p.PaymentStatus)
                        .FirstOrDefault(),
                    IsPaid = b.Payments.Any(p => p.PaymentStatus == "Paid")
                })
                .FirstOrDefault();

            if (booking == null)
                return null;

            return new ProviderBookingDetailsViewModel
            {
                BookingId = booking.BookingId,
                CustomerName = booking.CustomerName,
                CustomerPhone = booking.CustomerPhone,
                ServiceName = booking.ServiceName,
                BookingAddress = booking.BookingAddress,
                ServiceDate = booking.ServiceDate,
                ServiceTime = booking.ServiceTime,
                Amount = booking.Amount,
                BookingStatus = booking.BookingStatus,
                PaymentStatus = booking.PaymentStatus ?? "Pending",
                IsPaid = booking.IsPaid
            };
        }
    }
    
}