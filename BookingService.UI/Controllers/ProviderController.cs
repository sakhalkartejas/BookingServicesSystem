using BookingService.DAL;
using BookingService.DAL.Implementations;
using BookingService.Models.Enums;
using BookingService.Models.ViewModels;
using BookingService.Services;
using BookingService.UI.Hubs;
using BookingService.UI.Services;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Text.RegularExpressions;

namespace BookingService.UI.Controllers
{
    [Authorize(Roles = "Provider")]
    public class ProviderController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IBookingRepository _bookingRepository;
        private readonly IHubContext<NotificationHub> _hub;
        private readonly IHubContext<ChatHub> _chatHub;
        private readonly IHubContext<SendLocationHub> _sendLocationHub;
        private readonly NotificationService _notificationService;

        public ProviderController(
            IBookingRepository bookingRepository,
            IHubContext<NotificationHub> hub,
            IHubContext<ChatHub> chatHub,
            IHubContext<SendLocationHub> sendLocationHub,
            AppDbContext context,
            NotificationService notificationService)
        {
            _bookingRepository = bookingRepository;
            _context = context;
            _hub = hub;
            _chatHub = chatHub;
            _sendLocationHub = sendLocationHub;
            _notificationService = notificationService;
        }

        [HttpPost]
        public IActionResult MarkNotificationRead(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (!userId.HasValue)
                return Json(new { success = false });

            var notif = _context.Notifies.FirstOrDefault(x => x.NotificationId == id && x.UserId == userId.Value);

            if (notif == null)
                return Json(new { success = false });

            notif.IsRead = true;
            _context.SaveChanges();

            return Json(new { success = true });
        }

        [HttpGet]
        public IActionResult GetProviderLocation()
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return Json(new { success = false });

            var provider = _context.ProviderProfiles
                .FirstOrDefault(x => x.UserId == userId.Value);

            if (provider == null)
                return Json(new { success = false });

            var providerLocation = _context.ProviderLiveLocations
                .FirstOrDefault(x => x.ProviderId == provider.ProviderId);

            if (providerLocation == null)
                return Json(new { success = true, providerLat = (double?)null, providerLng = (double?)null });

            return Json(new
            {
                success = true,
                providerLat = providerLocation.Latitude,
                providerLng = providerLocation.Longitude,
                updated = providerLocation.UpdatedTime?.ToString("hh:mm tt")
            });
        }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            // If session is missing but the user is authenticated via cookie, restore important session values from claims.
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null && HttpContext.User?.Identity?.IsAuthenticated == true)
            {
                var idClaim = HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(idClaim, out var restoredId))
                {
                    HttpContext.Session.SetInt32("UserId", restoredId);
                    HttpContext.Session.SetString("Name", HttpContext.User.Identity.Name ?? string.Empty);
                    var roleClaim = HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;
                    HttpContext.Session.SetString("Role", roleClaim);
                }
            }

            userId = HttpContext.Session.GetInt32("UserId");

            if (userId != null)
            {
                ViewBag.NotificationCount = _context.Notifies
                    .Count(x => x.UserId == userId && x.IsRead == false);
            }

            base.OnActionExecuting(context);
        }

        // ================= DASHBOARD =================
        [HttpGet]
        public IActionResult Dashboard()
        {
            LoadNotifications();
            // CHECK LOGIN
            var userId =
                HttpContext.Session.GetInt32("UserId");

            if (!userId.HasValue)
            {
                return RedirectToAction(
                    "Login",
                    "Auth");
            }

            // CHECK ROLE
            var role =
                HttpContext.Session.GetString("Role");

            if (role != "Provider")
            {
                return RedirectToAction(
                    "Login",
                    "Auth");
            }

            // TRY TO FIND PROVIDER PROFILE
            var provider =
                _context.ProviderProfiles
                .FirstOrDefault(x =>
                    x.UserId == userId.Value);

            // DASHBOARD MODEL - reduce DB calls by building queryables once
            ProviderDashboardViewModel model;

            if (provider == null)
            {
                model = new ProviderDashboardViewModel
                {
                    ProviderName = HttpContext.Session.GetString("Name") ?? "Provider",
                    IsAvailable = true,
                    Status = "Offline",
                    AverageRating = 0,
                    TotalBookings = 0,
                    PendingBookings = 0,
                    CompletedBookings = 0,
                    CancelledBookings = 0,
                    TotalEarnings = 0,
                    TodayEarnings = 0
                };
            }
            else
            {
                var providerId = provider.ProviderId;

                var bookings = _context.Bookings.Where(x => x.ProviderId == providerId);
                var reviews = _context.Reviews.Where(x => x.ProviderId == providerId);
                var payments = _context.Payments.Where(x => x.Booking != null && x.Booking.ProviderId == providerId);

                // Resolve provider user info
                var user = _context.AppUsers.FirstOrDefault(u => u.UserId == provider.UserId);

                // Services offered by provider (for counting SentToProviders)
                var serviceIds = _context.ProviderServices
                    .Where(ps => ps.ProviderId == providerId)
                    .Select(ps => ps.ServiceId)
                    .ToList();

                // Materialize booking service ids and provider service ids, then count intersection in-memory
                var bookingServiceIds = _context.Bookings
                    .Where(b => b.BookingStatus == "SentToProviders")
                    .Select(b => b.ServiceId)
                    .ToList(); // List<int?>

                var sentToProvidersCount = bookingServiceIds
                    .Count(id => id.HasValue && serviceIds.Contains(id.Value));

                model = new ProviderDashboardViewModel
                {
                    ProviderName = user?.FullName ?? HttpContext.Session.GetString("Name") ?? "Provider",
                    ProfileImage = user?.ProfileImage,
                    IsAvailable = provider.IsAvailable ?? true,
                    Status = provider.IsAvailable == true ? "Available" : "Offline",

                    AverageRating = reviews.Any()
                        ? reviews.Average(x => (decimal?)x.Rating) ?? 0
                        : 0,

                    TotalBookings = bookings.Count(),

                    // Pending requests = pending assigned bookings + bookings sent to providers for provider services
                    PendingBookings = bookings.Count(x => (x.BookingStatus ?? "").Replace(" ", "") == BookingStatus.Pending.ToString())
                                     + sentToProvidersCount,

                    // Consider 'Paid' as 'Completed' for provider statistics
                    CompletedBookings = bookings.Count(x => ((x.BookingStatus ?? "").Replace(" ", "") == BookingStatus.Completed.ToString()) || ((x.BookingStatus ?? "") == "Paid")),
                    CancelledBookings = bookings.Count(x => (x.BookingStatus ?? "").Replace(" ", "") == BookingStatus.Cancelled.ToString()),

                    TotalEarnings = payments.Where(x => x.PaymentStatus == "Paid").Sum(x => (decimal?)x.Amount) ?? 0,

                    TodayEarnings = payments
                        .Where(x => x.PaymentStatus == "Paid"
                                    && x.PaymentDate.HasValue
                                    && x.PaymentDate.Value.Date == DateTime.Today)
                        .Sum(x => (decimal?)x.Amount) ?? 0
                };
            }

            // Determine if profile is incomplete (missing address or no provider services/categories)
            bool isProfileIncomplete = false;

            if (provider == null)
            {
                isProfileIncomplete = true;
            }
            else
            {
                // check required fields: user address, provider skills, aadhaar and at least one service
                var user = _context.AppUsers.FirstOrDefault(x => x.UserId == provider.UserId);
                bool hasAddress = !string.IsNullOrWhiteSpace(user?.Address);
                bool hasSkills = !string.IsNullOrWhiteSpace(provider.Skills);
                bool hasAadhaar = !string.IsNullOrWhiteSpace(provider.AadhaarNumber);

                var hasServices = _context.ProviderServices.Any(ps => ps.ProviderId == provider.ProviderId);

                if (!(hasAddress && hasSkills && hasAadhaar && hasServices))
                    isProfileIncomplete = true;
            }

            ViewBag.ProfileIncomplete = isProfileIncomplete;

            // UPCOMING BOOKINGS
            ViewBag.UpcomingBookings =
                provider != null
                ? _context.Bookings
                    .Where(x =>
                        x.ProviderId ==
                        provider.ProviderId)
                    .Include(x => x.User)
                    .Include(x => x.Service)
                    .OrderBy(x => x.ServiceDate)
                    .Take(5)
                    .Select(x =>
                        new ProviderUpcomingBookingViewModel
                        {
                            BookingId =
                                x.BookingId,

                            CustomerName =
                                x.User != null
                                    ? x.User.FullName
                                    : "Customer",

                            ServiceName =
                                x.Service != null
                                    ? x.Service.ServiceName
                                    : "Service",

                            BookingDate =
                                x.ServiceDate ??
                                DateTime.Now,

                            TimeSlot =
                                x.ServiceTime ??
                                "N/A",

                            Status =
                                x.BookingStatus ??
                                "Pending"
                        })
                    .ToList()
                : new List<ProviderUpcomingBookingViewModel>();

            // RECENT REVIEWS
            ViewBag.RecentReviews =
                provider != null
                ? _context.Reviews
                    .Where(x =>
                        x.ProviderId ==
                        provider.ProviderId)
                    .Include(x => x.User)
                    .OrderByDescending(x =>
                        x.ReviewDate)
                    .Take(5)
                    .Select(x =>
                        new ProviderRecentReviewViewModel
                        {
                            CustomerName =
                                x.User != null
                                    ? x.User.FullName
                                    : "Customer",

                            Rating =
                                x.Rating,

                            Comment =
                                x.ReviewText ?? "",

                            ReviewDate =
                                x.ReviewDate ??
                                DateTime.Now
                        })
                    .ToList()
                : new List<ProviderRecentReviewViewModel>();

            return View(model);
        }

        // ================= BOOKING REQUESTS =================
        public IActionResult BookingRequests()
        {
            LoadNotifications();
            var userId =
                HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var provider =
                _context.ProviderProfiles
                .FirstOrDefault(x => x.UserId == userId);

            if (provider == null)
                return RedirectToAction("Dashboard");

            var model =
                _context.Bookings
                .Where(x =>
                    // Include bookings assigned to this provider
                    (
                        x.ProviderId == provider.ProviderId
                    )
                    // Also include bookings that were sent to providers for this service
                    || (
                        (x.BookingStatus == "SentToProviders")
                        && x.ServiceId.HasValue
                        && _context.ProviderServices.Any(ps => ps.ProviderId == provider.ProviderId && ps.ServiceId == x.ServiceId.Value)
                    )
                    &&
                    (
                        (x.BookingStatus ?? "").Replace(" ", "") == BookingService.Models.Enums.BookingStatus.Pending.ToString()
                        || (x.BookingStatus ?? "").Replace(" ", "") == BookingService.Models.Enums.BookingStatus.Accepted.ToString()
                        || (x.BookingStatus ?? "").Replace(" ", "") == "OtpVerified"
                        || (x.BookingStatus ?? "").Replace(" ", "") == BookingService.Models.Enums.BookingStatus.InProgress.ToString()
                        || (x.BookingStatus ?? "").Replace(" ", "") == BookingService.Models.Enums.BookingStatus.WaitingForCustomerConfirmation.ToString()
                        || (x.BookingStatus ?? "") == "SentToProviders"
                    ))
                .Include(x => x.User)
                .Include(x => x.Service)
                .OrderBy(x => (x.BookingStatus ?? "").Replace(" ", "") == BookingStatus.Pending.ToString())
                .ThenByDescending(x => x.BookingId)
                .Select(x =>
                    new ProviderBookingRequestViewModel
                    {
                        BookingId = x.BookingId,

                        CustomerName =
                            x.User != null
                            ? x.User.FullName
                            : "Customer",

                        ServiceName =
                            x.Service != null
                            ? x.Service.ServiceName
                            : "Service",

                        ServiceDate =
                            x.ServiceDate ?? DateTime.Now,

                        ServiceTime =
                            x.ServiceTime ?? "",

                        Address =
                            x.BookingAddress ?? "",

                        Amount =
                            x.TotalAmount ?? 0,

                        Status =
                            x.BookingStatus ?? "",

                        OtpCode =
                            x.Otpcode ?? "",

                        IsOtpVerified =
                            x.IsOtpverified ?? false
                    })
                .ToList();

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> AcceptBooking(int id)
        {
            LoadNotifications();
            var booking =
                _context.Bookings
                .FirstOrDefault(x =>
                    x.BookingId == id);

            if (booking == null)
            {
                return Json(new
                {
                    success = false
                });
            }

            // If this booking was previously sent to providers (unassigned), assign it to the
            // currently-logged-in provider so they become the owner of the booking.
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId.HasValue)
            {
                var provider = _context.ProviderProfiles.FirstOrDefault(p => p.UserId == userId.Value);
                if (provider != null && (!booking.ProviderId.HasValue || booking.ProviderId == 0))
                {
                    booking.ProviderId = provider.ProviderId;
                }
            }

            BookingService.Models.Enums.BookingStatus? previous = booking.BookingStatusEnum;
            BookingService.Models.Enums.BookingStatus target = BookingService.Models.Enums.BookingStatus.Accepted;

            BookingService.UI.Services.BookingStateMachine.Validate(
                previous ?? BookingService.Models.Enums.BookingStatus.Pending,
                target
            );

            booking.BookingStatus = target.ToString();

            await _context.SaveChangesAsync();

            // audit
            var auditSvc = new BookingService.UI.Services.BookingAuditService(_context);
            auditSvc.Log(booking.BookingId, previous, target, HttpContext.Session.GetString("Name") ?? "Provider");

            await _notificationService.SendAsync(
               booking.UserId ?? 0,
               $"Provider accepted your booking #{booking.BookingId}"
            );

            return Json(new
            {
                success = true
            });
        }

        [HttpPost]
        public async Task<IActionResult> RejectBooking(int id)
        {
            LoadNotifications();
            var booking =
                _context.Bookings
                .FirstOrDefault(x =>
                    x.BookingId == id);

            if (booking == null)
            {
                return Json(new
                {
                    success = false
                });
            }

            // If this booking was unassigned (SentToProviders) and the current provider is acting on it,
            // assign it to this provider so rejected bookings appear in their history.
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId.HasValue)
            {
                var provider = _context.ProviderProfiles.FirstOrDefault(p => p.UserId == userId.Value);
                if (provider != null && (!booking.ProviderId.HasValue || booking.ProviderId == 0))
                {
                    booking.ProviderId = provider.ProviderId;
                }
            }

            BookingService.Models.Enums.BookingStatus? previous = booking.BookingStatusEnum;
            var target = BookingService.Models.Enums.BookingStatus.Rejected;

            BookingService.UI.Services.BookingStateMachine.Validate(
                previous ?? BookingService.Models.Enums.BookingStatus.Pending,
                target
            );

            booking.BookingStatus = target.ToString();

            await _context.SaveChangesAsync();

            var auditSvc = new BookingService.UI.Services.BookingAuditService(_context);
            auditSvc.Log(booking.BookingId, previous, target, HttpContext.Session.GetString("Name") ?? "Provider");

            // notify user that provider rejected the booking
            if (booking.UserId.HasValue)
            {
                try
                {
                    await _notificationService.SendAsync(booking.UserId.Value, $"Provider rejected your booking #{booking.BookingId}");
                }
                catch
                {
                    // do not break flow on notification failure
                }
            }

            return Json(new
            {
                success = true
            });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateBookingStatus(int bookingId,string status)
        {
            LoadNotifications();
            var booking =
                _context.Bookings
                .FirstOrDefault(x =>
                    x.BookingId ==
                    bookingId);

            if (booking == null)
            {
                return Json(new
                {
                    success = false
                });
            }


            // parse status argument to enum if possible
            BookingService.Models.Enums.BookingStatus parsed;
            if (!Enum.TryParse<BookingService.Models.Enums.BookingStatus>(status?.Replace(" ", ""), out parsed))
            {
                return Json(new { success = false, message = "Invalid status" });
            }

            BookingService.Models.Enums.BookingStatus? previous = booking.BookingStatusEnum;

            BookingService.UI.Services.BookingStateMachine.Validate(
                previous ?? BookingService.Models.Enums.BookingStatus.Pending,
                parsed
            );

            booking.BookingStatus = parsed.ToString();

            await _context.SaveChangesAsync();

            var auditSvc = new BookingService.UI.Services.BookingAuditService(_context);
            auditSvc.Log(booking.BookingId, previous, parsed, HttpContext.Session.GetString("Name") ?? "Provider");

            return Json(new
            {
                success = true
            });
        }

        // ================= ACTIVE BOOKINGS =================
        public IActionResult ActiveBookings()
        {
            LoadNotifications();

            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Auth");

            // capture non-null user id for queries to satisfy nullable analysis
            var uid = userId.Value;

            var provider = _context.ProviderProfiles
                .FirstOrDefault(x => x.UserId == uid);

            if (provider == null)
                return RedirectToAction("EditProfile");

                var model = _context.Bookings
                .Where(x =>
                    x.ProviderId == provider.ProviderId &&
                    (x.BookingStatus == BookingService.Models.Enums.BookingStatus.Accepted.ToString()
                    || x.BookingStatus == BookingService.Models.Enums.BookingStatus.InProgress.ToString()))
                .Include(x => x.User)
                .Include(x => x.Service)
                // show newest accepted bookings first so recently accepted bookings appear on top
                .OrderByDescending(x => x.BookingId)
                .Select(x => new ProviderActiveBookingViewModel
                {
                    BookingId = x.BookingId,

                    CustomerName =
                        x.User != null
                        ? x.User.FullName
                        : "Customer",

                    CustomerId = x.UserId ?? 0,

                    ServiceName =
                        x.Service != null
                        ? x.Service.ServiceName
                        : "Service",

                    ServiceDate =
                        x.ServiceDate ?? DateTime.Now,

                    ServiceTime =
                        x.ServiceTime ?? "N/A",

                    Address =
                        x.BookingAddress ?? "N/A",

                    Amount =
                        x.TotalAmount ?? 0,

                    BookingStatus =
                        x.BookingStatus ?? "Pending"
                })
                .ToList();

            // Compute unread chat counts for provider as receiver grouped by booking
            var providerUserId = userId.Value;
            var unreadMap = _context.ChatMessages
                .Where(m => m.ReceiverId == providerUserId && m.IsRead != true && m.BookingId != null)
                .GroupBy(m => m.BookingId!.Value)
                .Select(g => new { BookingId = g.Key, Count = g.Count() })
                .ToList()
                .ToDictionary(x => x.BookingId, x => x.Count);

            foreach (var b in model)
            {
                if (unreadMap.TryGetValue(b.BookingId, out var c))
                    b.UnreadCount = c;
            }

            return View(model);
        }



        // =====================================
        // START SERVICE
        // =====================================
        [HttpPost]
    public async Task<IActionResult> StartService(int bookingId)
    {
        LoadNotifications();

        var booking = _context.Bookings
            .FirstOrDefault(x => x.BookingId == bookingId);

        if (booking == null)
        {
            return Json(new
            {
                success = false,
                message = "Booking not found"
            });
        }

        // ✅ STATE CHECK
        if (booking.BookingStatusEnum != BookingService.Models.Enums.BookingStatus.Accepted)
        {
            return Json(new
            {
                success = false,
                message = "Booking must be in Accepted state"
            });
        }

        // ✅ STATE MACHINE VALIDATION
        var previous = booking.BookingStatusEnum ?? BookingService.Models.Enums.BookingStatus.Pending;
        var target = BookingService.Models.Enums.BookingStatus.InProgress;

        BookingService.UI.Services.BookingStateMachine.Validate(
            previous,
            target
        );

        booking.BookingStatus = target.ToString();

        await _context.SaveChangesAsync();

        // ✅ NOTIFICATION
            await _notificationService.SendAsync(
            booking.UserId ?? 0,
            "Provider has started your service."
        );

        return Json(new
        {
            success = true,
            message = "Service started successfully"
        });
    }

    // =====================================
    // COMPLETE SERVICE
    // =====================================
        [HttpPost]
        public async Task<IActionResult> CompleteService(int bookingId)
        {
            LoadNotifications();
            var booking = _context.Bookings
                .FirstOrDefault(x =>
                    x.BookingId == bookingId);

            if (booking == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Booking not found"
                });
            }

            // SAFETY CHECK
        if (booking.BookingStatusEnum != BookingService.Models.Enums.BookingStatus.InProgress)
            {
                return Json(new
                {
                    success = false,
                    message =
                        "Service is not in progress"
                });
            }

            // DO NOT COMPLETE DIRECTLY
            BookingService.Models.Enums.BookingStatus? previous = booking.BookingStatusEnum;
            var target = BookingService.Models.Enums.BookingStatus.WaitingForCustomerConfirmation;

            BookingService.UI.Services.BookingStateMachine.Validate(
                previous ?? BookingService.Models.Enums.BookingStatus.Pending,
                target
            );

            booking.BookingStatus = target.ToString();

            await _context.SaveChangesAsync();


            await _notificationService.SendAsync(
            booking.Provider?.UserId ?? 0,
            "Payment received for Booking #" + booking.BookingId
             );

            return Json(new
            {
                success = true,
                message =
                    "Completion request sent to customer"
            });
        }

        [HttpPost]
        public async Task<IActionResult> CancelBooking(int bookingId)
        {
            LoadNotifications();
            var booking = _context.Bookings
                .FirstOrDefault(x => x.BookingId == bookingId);

            if (booking == null)
                return Json(new
                {
                    success = false,
                    message = "Booking not found"
                });


            booking.BookingStatus = "Cancelled";

            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = "Booking cancelled"
            });
        }

        [HttpPost]
        public async Task<IActionResult> RescheduleBooking(int bookingId)
        {
            LoadNotifications();

            var booking = _context.Bookings.FirstOrDefault(x => x.BookingId == bookingId);
            if (booking == null)
                return Json(new { success = false, message = "Booking not found" });

            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue)
                return Json(new { success = false, message = "Login required" });

            var provider = _context.ProviderProfiles.FirstOrDefault(p => p.UserId == userId.Value);
            if (provider == null)
                return Json(new { success = false, message = "Provider profile not found" });

            var isOwner = booking.ProviderId == provider.ProviderId;
            var isSentToProviders = !isOwner && (booking.BookingStatus ?? "") == "SentToProviders" && booking.ServiceId.HasValue
                                     && _context.ProviderServices.Any(ps => ps.ProviderId == provider.ProviderId && ps.ServiceId == booking.ServiceId.Value);

            if (!isOwner && !isSentToProviders)
                return Json(new { success = false, message = "Not authorised to reschedule this booking" });

            var previous = booking.BookingStatusEnum;
            var target = BookingService.Models.Enums.BookingStatus.Cancelled;

            BookingService.UI.Services.BookingStateMachine.Validate(previous ?? BookingService.Models.Enums.BookingStatus.Pending, target);

            booking.BookingStatus = target.ToString();
            await _context.SaveChangesAsync();

            var auditSvc = new BookingService.UI.Services.BookingAuditService(_context);
            auditSvc.Log(booking.BookingId, previous, target, HttpContext.Session.GetString("Name") ?? "Provider");

            if (booking.UserId.HasValue)
            {
                var msg = $"RescheduleRequest:Booking#{booking.BookingId}";
                await _notificationService.SendAsync(booking.UserId.Value, msg);
            }

            return Json(new { success = true, message = "Reschedule requested: booking cancelled and customer notified" });
        }

        // ================= BOOKING HISTORY =================
        public IActionResult BookingHistory(string status)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var provider = _context.ProviderProfiles
                .FirstOrDefault(x => x.UserId == userId);

            if (provider == null)
                return RedirectToAction("EditProfile");

            var query = _context.Bookings
                .Where(x => x.ProviderId == provider.ProviderId)
                .Include(x => x.User)
                .Include(x => x.Service)
                .AsQueryable();

            // FILTER
            if (!string.IsNullOrEmpty(status) && status != "All")
            {
                // Treat 'Completed' filter as including both Completed and Paid statuses
                if (status == "Completed")
                {
                    query = query.Where(x => x.BookingStatus == "Completed" || x.BookingStatus == "Paid");
                }
                else
                {
                    query = query.Where(x => x.BookingStatus == status);
                }
            }

            var model = query
                .OrderByDescending(x => x.ServiceDate)
                .Select(x => new ProviderBookingHistoryViewModel
                {
                    BookingId = x.BookingId,
                    CustomerName = x.User != null ? x.User.FullName : "",
                    ServiceName = x.Service != null ? x.Service.ServiceName : "",
                    ServiceDate = x.ServiceDate ?? DateTime.Now,
                        ServiceTime = x.ServiceTime ?? "",
                        Address = x.BookingAddress ?? "",
                    Amount = x.TotalAmount ?? 0,
                    // Normalize display so that 'Paid' appears as 'Completed' to providers
                    BookingStatus = (x.BookingStatus == "Paid") ? "Completed" : (x.BookingStatus ?? "")
                })
                .ToList();

            return View(model);
        }

        public IActionResult MyBookings()
        {
            LoadNotifications();
            var userId =
                HttpContext.Session.GetInt32("UserId");

            if (!userId.HasValue)
                return RedirectToAction("Login", "Auth");

            var uid = userId.Value;

            var model = _context.Bookings
                .Where(x => x.UserId == uid)
                .Include(x => x.Service!)
                    .ThenInclude(s => s.Category)
                .Include(x => x.Provider!)
                    .ThenInclude(p => p.User)
                .Select(x =>
                    new UserBookingViewModel
                    {
                        BookingId = x.BookingId,

                        ServiceName =
                            x.Service != null ? x.Service.ServiceName ?? string.Empty : string.Empty,

                        CategoryName =
                            (x.Service != null && x.Service.Category != null) ? x.Service.Category.CategoryName ?? string.Empty : string.Empty,

                        ProviderName =
                            (x.Provider != null && x.Provider.User != null) ? x.Provider.User.FullName ?? string.Empty : string.Empty,

                        BookingDate =
                            x.BookingDate,

                        ServiceDate =
                            x.ServiceDate,

                        ServiceTime =
                            x.ServiceTime,

                        BookingAddress =
                            x.BookingAddress,

                        TotalAmount =
                            x.TotalAmount,

                        BookingStatus =
                            x.BookingStatus,

                        IsOtpVerified =
                            x.IsOtpverified,

                        ShowConfirmationButtons =
                            x.BookingStatus ==
                            "WaitingForCustomerConfirmation"
                    })
                .ToList();

            return View(model);
        }

        [HttpGet]
        public IActionResult BookingDetails(int id)
        {
            LoadNotifications();

            // Ensure the current user is a logged-in provider and resolve their provider profile.
            var userId = HttpContext.Session.GetInt32("UserId");

            if (!userId.HasValue)
                return RedirectToAction("Login", "Auth");

            var provider = _context.ProviderProfiles
                .FirstOrDefault(x => x.UserId == userId.Value);

            if (provider == null)
                return RedirectToAction("EditProfile");

            // Load booking by id first (may be unassigned when status is SentToProviders)
            var booking = _context.Bookings
                .Include(x => x.User)
                .Include(x => x.Service)
                .FirstOrDefault(x => x.BookingId == id);

            if (booking == null)
            {
                TempData["Error"] = "Booking not found";
                return RedirectToAction("BookingRequests");
            }

            // Allow access when booking is assigned to this provider
            var isOwner = booking.ProviderId == provider.ProviderId;

            // Also allow access when booking was sent to providers for this service
            var isSentToProvidersViewable = false;
            if (!isOwner && (booking.BookingStatus ?? "") == "SentToProviders" && booking.ServiceId.HasValue)
            {
                isSentToProvidersViewable = _context.ProviderServices
                    .Any(ps => ps.ProviderId == provider.ProviderId && ps.ServiceId == booking.ServiceId.Value);
            }

            if (!isOwner && !isSentToProvidersViewable)
            {
                TempData["Error"] = "Booking not found";
                return RedirectToAction("BookingRequests");
            }

            var steps = new List<string>
    {
        "Pending",
        "Accepted",
        "InProgress",
        "WaitingForCustomerConfirmation",
        "Completed",
        "Paid",
        "Review"
    };

            bool IsBefore(string step, string current)
            {
                return steps.IndexOf(step) < steps.IndexOf(current);
            }

            var model = new ProviderBookingDetailsViewModel
            {
                BookingId = booking.BookingId,

                CustomerName = booking.User?.FullName ?? "",
                CustomerPhone = booking.User?.PhoneNumber ?? "",

                ServiceName = booking.Service?.ServiceName ?? "",
                BookingAddress = booking.BookingAddress ?? "",

                ServiceDate = booking.ServiceDate,
                ServiceTime = booking.ServiceTime ?? "",

                Amount = booking.TotalAmount ?? 0,

                BookingStatus = booking.BookingStatus ?? "",

                PaymentStatus = "Pending",
                IsPaid = booking.BookingStatus == "Paid",

                CanStart = booking.BookingStatus == "Accepted",
                CanComplete = booking.BookingStatus == "InProgress",
                WaitingForCustomerConfirmation =
                    booking.BookingStatus == "WaitingForCustomerConfirmation",

                // ✅ TIMELINE BUILD
                Timeline = steps.Select(s => new BookingTimelineStepViewModel
                {
                    StatusKey = s,

                    Title = s switch
                    {
                        "Pending" => "Booking Requested",
                        "Accepted" => "Provider Accepted",
                        "InProgress" => "Service Started",
                        "WaitingForCustomerConfirmation" => "Waiting Customer Confirmation",
                        "Completed" => "Service Completed",
                        "Paid" => "Payment Completed",
                        "Review" => "Review Given",
                        _ => s
                    },

                    IsCompleted = IsBefore(s, booking.BookingStatus ?? "Pending"),
                    IsActive = booking.BookingStatus == s

                }).ToList()
            };

            return View(model);
        }

        // ================= AVAILABILITY =================
        public IActionResult Availability()
        {
            LoadNotifications();

            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var provider = _context.ProviderProfiles
                .FirstOrDefault(x => x.UserId == userId);

            if (provider == null)
                return RedirectToAction("EditProfile");

            var model = new ProviderAvailabilityViewModel
            {
                IsAvailable = provider.IsAvailable ?? false,
                Status = provider.IsAvailable == true ? "Available" : "Not Available"
            };

            return View(model);
        }

        [HttpPost]
        public IActionResult ToggleAvailability(bool isAvailable)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return Json(new { success = false });

            var provider = _context.ProviderProfiles
                .FirstOrDefault(x => x.UserId == userId);

            if (provider == null)
                return Json(new { success = false });

            provider.IsAvailable = isAvailable;

            _context.SaveChanges();

            return Json(new
            {
                success = true,
                status = isAvailable ? "Available" : "Not Available"
            });
        }

        // ================= ATTENDANCE =================
        public IActionResult Attendance()
        {
            LoadNotifications();

            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var provider = _context.ProviderProfiles
                .FirstOrDefault(x => x.UserId == userId);

            if (provider == null)
                return RedirectToAction("EditProfile");

            var today = DateOnly.FromDateTime(DateTime.Today);

            var attendance = _context.ProviderAttendances
                .Where(x => x.ProviderId == provider.ProviderId);

            var todayRecord = attendance
                .FirstOrDefault(x => x.AttendanceDate == today);

            var totalDays = (DateTime.Today - DateTime.Today.AddDays(-30)).Days;

            var presentDays = attendance.Count(x => x.Status == "Present");

            var model = new ProviderAttendanceViewModel
            {
                ProviderId = provider.ProviderId,
                FullName = HttpContext.Session.GetString("Name") ?? "",
                Email = "",
                PhoneNumber = "",

                IsAvailable = provider.IsAvailable ?? false,

                PresentDays = presentDays,
                AbsentDays = totalDays - presentDays,

                AttendancePercentage = totalDays == 0 ? 0 : (presentDays * 100) / totalDays,

                TodayDate = today,
                HasCheckedInToday = todayRecord?.CheckInTime != null,
                HasCheckedOutToday = todayRecord?.CheckOutTime != null,

                TodayCheckIn = todayRecord?.CheckInTime,
                TodayCheckOut = todayRecord?.CheckOutTime,

                TodayStatus = todayRecord?.Status ?? "Not Marked"
            };

            return View(model);
        }


        [HttpPost]
        public async Task<IActionResult> CheckIn()
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return Json(new { success = false, message = "Login required" });

            var provider = _context.ProviderProfiles
                .FirstOrDefault(x => x.UserId == userId);

            if (provider == null)
                return Json(new { success = false });

            var today = DateOnly.FromDateTime(DateTime.Today);

            var existing = _context.ProviderAttendances
                .FirstOrDefault(x => x.ProviderId == provider.ProviderId
                                  && x.AttendanceDate == today);

            if (existing != null && existing.CheckInTime != null)
            {
                return Json(new { success = false, message = "Already checked in" });
            }

            if (existing == null)
            {
                existing = new ProviderAttendance
                {
                    ProviderId = provider.ProviderId,
                    AttendanceDate = today,
                    CheckInTime = DateTime.Now,
                    Status = "Present"
                };

                _context.ProviderAttendances.Add(existing);
            }
            else
            {
                existing.CheckInTime = DateTime.Now;
                existing.Status = "Present";
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Checked in successfully" });
        }

        [HttpPost]
        public async Task<IActionResult> CheckOut()
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return Json(new { success = false });

            var provider = _context.ProviderProfiles
                .FirstOrDefault(x => x.UserId == userId);

            if (provider == null)
                return Json(new { success = false });

            var today = DateOnly.FromDateTime(DateTime.Today);

            var record = _context.ProviderAttendances
                .FirstOrDefault(x => x.ProviderId == provider.ProviderId
                                  && x.AttendanceDate == today);

            if (record == null)
                return Json(new { success = false, message = "Check-in first" });

            if (record.CheckOutTime != null)
                return Json(new { success = false, message = "Already checked out" });

            record.CheckOutTime = DateTime.Now;

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Checked out successfully" });
        }

        public async Task MarkAbsentUsers()
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            var providers = _context.ProviderProfiles.ToList();

            foreach (var p in providers)
            {
                var exists = _context.ProviderAttendances
                    .Any(x => x.ProviderId == p.ProviderId
                           && x.AttendanceDate == today);

                if (!exists)
                {
                    _context.ProviderAttendances.Add(new ProviderAttendance
                    {
                        ProviderId = p.ProviderId,
                        AttendanceDate = today,
                        Status = "Absent"
                    });
                }
            }

            await _context.SaveChangesAsync();
        }

        // ================= GPS TRACKING =================
        [HttpGet]
        public IActionResult GpsTracking(int? bookingId)
        {
            LoadNotifications();

            var userId =
                HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction(
                    "Login",
                    "Auth");

            var provider =
                _context.ProviderProfiles
                .FirstOrDefault(x =>
                    x.UserId == userId);

            if (provider == null)
                return RedirectToAction(
                    "Dashboard");

            // PROVIDER LIVE LOCATION
            var providerLocation =
                _context.ProviderLiveLocations
                .FirstOrDefault(x =>
                    x.ProviderId ==
                    provider.ProviderId);

            // ==============================
            // CASE 1 → SIDEBAR GPS CLICK
            // /Provider/GpsTracking
            // ==============================
            if (!bookingId.HasValue)
            {
                var model =
                    new ProviderGpsTrackingViewModel
                    {
                        BookingId = 0,

                        ProviderId =
                            provider.ProviderId,

                        UserId = 0,

                        CustomerName =
                            "No Customer Selected",

                        ProviderLatitude =
                            providerLocation?.Latitude,

                        ProviderLongitude =
                            providerLocation?.Longitude,

                        UserLatitude = null,
                        UserLongitude = null,

                        LastUpdated =
                            providerLocation?.UpdatedTime,

                        DistanceKm = 0
                    };

                return View(model);
            }

            // ==============================
            // CASE 2 → TRACK CUSTOMER
            // /Provider/GpsTracking?bookingId=5
            // ==============================

            var booking =
                _context.Bookings
                .Include(x => x.User)
                .FirstOrDefault(x =>
                    x.BookingId == bookingId
                    &&
                    x.ProviderId ==
                    provider.ProviderId);

            if (booking == null)
            {
                return RedirectToAction(
                    "ActiveBookings");
            }

            var userLocation =
                _context.UserLiveLocations
                .FirstOrDefault(x =>
                    x.UserId ==
                    booking.UserId);

            var bookingModel =
                new ProviderGpsTrackingViewModel
                {
                    BookingId =
                        booking.BookingId,

                    ProviderId =
                        provider.ProviderId,

                    UserId =
                        booking.UserId ?? 0,

                    CustomerName =
                        booking.User?.FullName
                        ?? "Customer",

                    ProviderLatitude =
                        providerLocation?.Latitude,

                    ProviderLongitude =
                        providerLocation?.Longitude,

                    UserLatitude =
                        userLocation?.Latitude,

                    UserLongitude =
                        userLocation?.Longitude,

                    LastUpdated =
                        providerLocation?.UpdatedTime
                };

            // DISTANCE
            if (providerLocation != null
                &&
                userLocation != null)
            {
                bookingModel.DistanceKm =
                    CalculateDistance(
                        (double)providerLocation.Latitude!,
                        (double)providerLocation.Longitude!,
                        (double)userLocation.Latitude!,
                        (double)userLocation.Longitude!
                    );
            }

            return View(bookingModel);
        }

        [HttpPost]
        public async Task<JsonResult> UpdateProviderLocation(decimal lat, decimal lng)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return Json(new { success = false });

            var provider = _context.ProviderProfiles
                .FirstOrDefault(x => x.UserId == userId);

            if (provider == null)
                return Json(new { success = false });

            var location = _context.ProviderLiveLocations
                .FirstOrDefault(x => x.ProviderId == provider.ProviderId);

            if (location == null)
            {
                location = new ProviderLiveLocation
                {
                    ProviderId = provider.ProviderId,
                    Latitude = lat,
                    Longitude = lng,
                    UpdatedTime = DateTime.Now
                };

                _context.ProviderLiveLocations.Add(location);
            }
            else
            {
                location.Latitude = lat;
                location.Longitude = lng;
                location.UpdatedTime = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true });

        }

        [HttpGet]
        public IActionResult GetTrackingData(int bookingId)
        {
            var booking = _context.Bookings
            .FirstOrDefault(x => x.BookingId == bookingId);

            if (booking == null)
                return Json(new { success = false });

            var providerLocation = _context.ProviderLiveLocations
                .FirstOrDefault(x => x.ProviderId == booking.ProviderId);

            var userLocation = _context.UserLiveLocations
                .FirstOrDefault(x => x.UserId == booking.UserId);

            if (providerLocation == null || userLocation == null)
            {
                return Json(new
                {
                    success = false
                });
            }

            var distance = CalculateDistance(
                (double)providerLocation.Latitude!,
                (double)providerLocation.Longitude!,
                (double)userLocation.Latitude!,
                (double)userLocation.Longitude!
            );

            return Json(new
            {
                success = true,

                providerLat = providerLocation.Latitude,
                providerLng = providerLocation.Longitude,

                userLat = userLocation.Latitude,
                userLng = userLocation.Longitude,

                distanceKm = Math.Round(distance, 2),

                updated =
                    providerLocation.UpdatedTime?
                    .ToString("hh:mm tt")
            });

        }

        private double CalculateDistance(
        double lat1,
        double lon1,
        double lat2,
        double lon2)
        {
            double R = 6371;

            double dLat =
                (lat2 - lat1) * Math.PI / 180;

            double dLon =
                (lon2 - lon1) * Math.PI / 180;

            double a =
                Math.Sin(dLat / 2) *
                Math.Sin(dLat / 2)
                +
                Math.Cos(lat1 * Math.PI / 180)
                *
                Math.Cos(lat2 * Math.PI / 180)
                *
                Math.Sin(dLon / 2)
                *
                Math.Sin(dLon / 2);

            double c =
                2 *
                Math.Atan2(
                    Math.Sqrt(a),
                    Math.Sqrt(1 - a));

            return R * c;

        }

        // ================= SERVICE HISTORY =================
        public IActionResult ServiceHistory(
    string search,
    string status,
    DateTime? fromDate,
    DateTime? toDate)
        {
            LoadNotifications();

            var userId =
                HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction(
                    "Login",
                    "Auth");

            var provider =
                _context.ProviderProfiles
                .FirstOrDefault(x =>
                    x.UserId == userId);

            if (provider == null)
                return RedirectToAction(
                    "Dashboard");

            var query =
                _context.Bookings
                .Where(x =>
                    x.ProviderId ==
                    provider.ProviderId
                    &&
                    (
                        x.BookingStatus == "Completed"
                        ||
                        x.BookingStatus == "Paid"
                    ))
                .Include(x => x.User)
                .Include(x => x.Service)
                .Include(x => x.Reviews)
                .Include(x => x.Payments)
                .AsQueryable();

            // SEARCH
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x =>
                    (x.User != null &&
                     x.User.FullName.Contains(search))
                    ||
                    (x.Service != null &&
                     x.Service.ServiceName.Contains(search)));
            }

            // STATUS FILTER
            if (!string.IsNullOrWhiteSpace(status)
                &&
                status != "All")
            {
                query = query.Where(x =>
                    x.BookingStatus == status);
            }

            // DATE FILTER
            if (fromDate.HasValue)
            {
                query = query.Where(x =>
                    x.ServiceDate >= fromDate);
            }

            if (toDate.HasValue)
            {
                query = query.Where(x =>
                    x.ServiceDate <= toDate);
            }

            var model =
                query
                // Order newest services first. If ServiceDate is null treat as MinValue so it appears last.
                .OrderByDescending(x => x.ServiceDate ?? DateTime.MinValue)
                .ThenByDescending(x => x.BookingId)
                .Select(x =>
                    new ProviderServiceHistoryViewModel
                    {
                        BookingId =
                            x.BookingId,

                        CustomerName =
                            x.User != null
                            ? x.User.FullName
                            : "Customer",

                        ServiceName =
                            x.Service != null
                            ? x.Service.ServiceName
                            : "Service",

                        ServiceDate =
                            x.ServiceDate ??
                            DateTime.Now,

                        ServiceTime =
                            x.ServiceTime ??
                            "N/A",

                        Address =
                            x.BookingAddress ??
                            "",

                        Amount =
                            x.TotalAmount ??
                            0,

                        BookingStatus =
                            x.BookingStatus ??
                            "Completed",

                        PaymentStatus =
                            x.Payments
                            .OrderByDescending(p =>
                                p.PaymentDate)
                            .Select(p =>
                                p.PaymentStatus)
                            .FirstOrDefault()
                            ?? "Pending",

                        PaymentDate =
                            x.Payments
                            .OrderByDescending(p =>
                                p.PaymentDate)
                            .Select(p =>
                                p.PaymentDate)
                            .FirstOrDefault(),

                        Rating = x.Reviews
                        .Select(r => r.Rating)
                        .FirstOrDefault(),

                        ReviewText =
                            x.Reviews
                            .Select(r =>
                                r.ReviewText)
                            .FirstOrDefault()
                            ?? ""
                    })
                .ToList();

            return View(model);
        }

        // ================= EARNINGS =================
        public IActionResult Earnings()
        {
            LoadNotifications();
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var provider = _context.ProviderProfiles
                .FirstOrDefault(x => x.UserId == userId);

            if (provider == null)
                return RedirectToAction("EditProfile");

            // capture provider id locally to avoid nullable comparisons in expression trees
            var provId = provider.ProviderId;

            var model = _context.Payments
                .Where(x => x.Booking != null && x.Booking.ProviderId == provId)
                .Include(x => x.Booking!)
                    .ThenInclude(b => b.User)
                .Include(x => x.Booking!)
                    .ThenInclude(b => b.Service)
                .OrderByDescending(x => x.PaymentDate)
                .Select(x => new ProviderEarningsViewModel
                {
                    BookingId = x.BookingId ?? 0,
                    ServiceName = x.Booking != null && x.Booking.Service != null ? x.Booking.Service.ServiceName : string.Empty,
                    CustomerName = x.Booking != null && x.Booking.User != null ? x.Booking.User.FullName : string.Empty,
                    Amount = x.Amount ?? 0,
                    PaymentDate = x.PaymentDate,
                    PaymentStatus = x.PaymentStatus ?? "",
                    BookingStatus = x.Booking != null ? x.Booking.BookingStatus ?? string.Empty : string.Empty
                })
                .ToList();

            ViewBag.TotalEarnings = model
                .Where(x => x.PaymentStatus == "Paid")
                .Sum(x => x.Amount);

            ViewBag.TodayEarnings = model
                .Where(x => x.PaymentStatus == "Paid"
                    && x.PaymentDate.HasValue 
                    && x.PaymentDate.Value.Date == DateTime.Today)
                .Sum(x => x.Amount);

            return View(model);
        }

        // ================= REVIEWS =================
        public IActionResult Reviews()
        {
            LoadNotifications();

            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var provider = _context.ProviderProfiles
                .FirstOrDefault(x => x.UserId == userId);

            if (provider == null)
                return RedirectToAction("EditProfile");

            // Resolve provider display name separately to avoid evaluating navigation properties
            // inside the EF LINQ expression (which can cause NullReference during funcletization).
            // Resolve provider display name safely: if provider.UserId missing, fall back to literal
            var providerName = provider.UserId.HasValue
                ? _context.AppUsers.Where(u => u.UserId == provider.UserId.Value).Select(u => u.FullName).FirstOrDefault() ?? "Provider"
                : "Provider";

            var reviews = _context.Reviews
                .Where(x => x.ProviderId == provider.ProviderId)
                .Include(x => x.User)
                .Include(x => x.Booking!)
                    .ThenInclude(b => b.Service)
                .OrderByDescending(x => x.ReviewDate)
                .Select(x => new ReviewViewModel
                {
                    ReviewId = x.ReviewId,

                    UserName = x.User != null ? x.User.FullName : "Customer",

                    // Use resolved providerName (primitive) to avoid EF trying to evaluate provider.User
                    ProviderName = providerName,

                    Rating = x.Rating,

                    ReviewText = x.ReviewText,

                    ReviewDate = x.ReviewDate,

                    BookingId = x.BookingId,

                    UserId = x.UserId,

                    ProviderId = x.ProviderId,

                    ServiceName = x.Booking != null && x.Booking.Service != null
                        ? x.Booking.Service.ServiceName
                        : "Service"
                })
                .ToList();

            // ================= STATS =================
            ViewBag.AverageRating = reviews.Any()
                ? reviews.Average(x => x.Rating ?? 0)
                : 0;

            ViewBag.TotalReviews = reviews.Count;

            ViewBag.FiveStars = reviews.Count(x => x.Rating == 5);
            ViewBag.FourStars = reviews.Count(x => x.Rating == 4);
            ViewBag.ThreeStars = reviews.Count(x => x.Rating == 3);
            ViewBag.TwoStars = reviews.Count(x => x.Rating == 2);
            ViewBag.OneStar = reviews.Count(x => x.Rating == 1);

            return View(reviews);
        }

        // ================= CHAT =================
        [HttpGet]
        public IActionResult Chat(int bookingId, int userId)
        {
            var providerUserId = HttpContext.Session.GetInt32("UserId");

            if (!providerUserId.HasValue)
                return RedirectToAction("Login", "Auth");

            var messages = _context.ChatMessages
                .Where(x => x.BookingId == bookingId)
                .OrderBy(x => x.SentDate)
                .Select(x => new ChatViewModel
                {
                    MessageId = x.MessageId,
                    SenderId = x.SenderId,
                    ReceiverId = x.ReceiverId,
                    MessageText = x.MessageText ?? string.Empty,
                    SentDate = x.SentDate ?? DateTime.Now
                })
                .ToList();

            ViewBag.BookingId = bookingId;
            ViewBag.CustomerId = userId;
            ViewBag.ProviderId = providerUserId.Value;

            return View(messages);
        }

        [HttpPost]
        public async Task<IActionResult> SendMessage(int bookingId, int receiverId, string message)
        {
            var senderId = HttpContext.Session.GetInt32("UserId");

            if (!senderId.HasValue)
                return Json(new { success = false });

            var chat = new ChatMessage
            {
                BookingId = bookingId,
                SenderId = senderId,
                ReceiverId = receiverId,
                MessageText = message,
                SentDate = DateTime.Now,
                IsRead = false
            };

            _context.ChatMessages.Add(chat);
            _context.SaveChanges();

            await _chatHub.Clients.User(receiverId.ToString())
                .SendAsync("ReceiveMessage", new
                {
                    bookingId,
                    senderId,
                    message,
                    time = DateTime.Now.ToString("HH:mm")
                });

            return Json(new { success = true });
        }


        [HttpGet]
        public IActionResult LoadMessages(int bookingId)
        {
            var messages = _context.ChatMessages
                .Where(x => x.BookingId == bookingId)
                .OrderBy(x => x.SentDate)
                .Select(x => new
                {
                    x.SenderId,
                    x.MessageText,
                    time = x.SentDate!.Value.ToString("HH:mm") 
                })
                .ToList();

            return Json(messages);
        }

        public IActionResult ChatInbox()
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            var chats = _context.ChatMessages
                .Where(x => x.SenderId == userId || x.ReceiverId == userId)
                .GroupBy(x => x.BookingId)
                .Select(g => new ChatInboxViewModel
                {
                    BookingId = g.Key,
                    LastMessage = g.OrderByDescending(x => x.SentDate).First().MessageText,
                    LastTime = g.Max(x => x.SentDate),
                    UnreadCount = g.Count(x => x.ReceiverId == userId && x.IsRead == false)
                })
                .ToList();

            return View(chats);
        }

        [HttpPost]
        public IActionResult MarkAsRead(int bookingId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            var messages = _context.ChatMessages
                .Where(x => x.BookingId == bookingId &&
                            x.ReceiverId == userId &&
                            x.IsRead == false)
                .ToList();

            foreach (var msg in messages)
            {
                msg.IsRead = true;
            }

            _context.SaveChanges();

            return Ok();
        }

        // ================= PROFILE =================
        public IActionResult Profile()
        {
            LoadNotifications();
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var user = _context.AppUsers
                .FirstOrDefault(x => x.UserId == userId);

            var provider = _context.ProviderProfiles
                .FirstOrDefault(x => x.UserId == userId);

            if (provider == null)
                return View(new ProviderProfileViewModel());

            // =========================
            // SERVICES (WITH ACTIVE STATUS)
            // =========================
            var providerServices = _context.ProviderServices
                .Where(x => x.ProviderId == provider.ProviderId)
                .Include(x => x.Service)
                .Select(x => new ServiceViewModel
                {
                    ServiceId = x.ServiceId,
                    ServiceName = x.Service != null ? x.Service.ServiceName : "Service",
                    IsActive = x.IsActive
                })
                .ToList();

            // =========================
            // CATEGORIES (DISTINCT FIXED)
            // =========================
            var providerCategories = _context.ProviderServices
                .Where(x => x.ProviderId == provider.ProviderId && x.Service != null && x.Service.Category != null)
                .Select(x => new CategoryViewModel
                {
                    CategoryId = x.Service!.CategoryId ?? 0,
                    CategoryName = x.Service!.Category!.CategoryName ?? string.Empty
                })
                .Distinct()
                .ToList();

            // =========================
            // VIEW MODEL
            // =========================
            var model = new ProviderProfileViewModel
            {
                ProviderId = provider.ProviderId,

                FullName = user?.FullName ?? "",
                Email = user?.Email ?? "",
                PhoneNumber = user?.PhoneNumber ?? "",
                ProfileImage = user?.ProfileImage,

                ExperienceYears = provider.ExperienceYears ?? 0,
                Skills = provider.Skills,
                AadhaarNumber = provider.AadhaarNumber,
                Address = user?.Address,

                Categories = providerCategories,
                Services = providerServices
            };

            return View(model);
        }

        // =========================
        // GET EDIT PROFILE
        // =========================
        public IActionResult EditProfile()
        {
            LoadNotifications();
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId == null)
                return RedirectToAction("Login", "Auth");

            var user = _context.AppUsers.FirstOrDefault(x => x.UserId == userId);
            var provider = _context.ProviderProfiles.FirstOrDefault(x => x.UserId == userId);



            List<ServiceSelection> selectedServices;
            if (provider == null)
            {
                selectedServices = new List<ServiceSelection>();
            }
            else
            {
                selectedServices = _context.ProviderServices
                    .Where(x => x.ProviderId == provider.ProviderId)
                    .Select(x => new ServiceSelection
                    {
                        ServiceId = x.ServiceId,
                        Name = x.Service != null ? x.Service.ServiceName : string.Empty,
                        IsActive = x.IsActive
                    })
                    .ToList();
            }
            
            var model = new ProviderProfileViewModel
            {
                ProviderId = provider?.ProviderId ?? 0,

                FullName = user?.FullName ?? "",
                Email = user?.Email ?? "",
                PhoneNumber = user?.PhoneNumber ?? "",
                ProfileImage = user?.ProfileImage,

                ExperienceYears = provider?.ExperienceYears ?? 0,
                Skills = provider?.Skills,
                AadhaarNumber = provider?.AadhaarNumber,
                Address = user?.Address,

                Categories = _context.Categories
                    .Select(x => new CategoryViewModel
                    {
                        CategoryId = x.CategoryId,
                        CategoryName = x.CategoryName
                    }).ToList(),

                Services = _context.Services
                    .Select(x => new ServiceViewModel
                    {
                        ServiceId = x.ServiceId,
                        ServiceName = x.ServiceName
                    }).ToList()
            };

            ViewBag.SelectedServicesJson =
                System.Text.Json.JsonSerializer.Serialize(selectedServices);

            return View(model);
        }

        // =========================
        // POST EDIT PROFILE (FINAL FIXED)
        // =========================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditProfile(ProviderProfileViewModel model, string SelectedServicesJson)
        {
            LoadNotifications();
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "Auth");

            // Normalize Aadhaar input: accept 12 digits or formatted xxxx-xxxx-xxxx
            // If the posted value is valid by our rules, clear any modelstate errors so validation message doesn't show old text
            var aadhaarPosted = Request.Form["AadhaarNumber"].ToString();
            if (!string.IsNullOrWhiteSpace(aadhaarPosted))
            {
                var digits = Regex.Replace(aadhaarPosted, "\\D", "");
                if (digits.Length == 12)
                {
                    // prefer formatted value for display
                    model.AadhaarNumber = aadhaarPosted.Contains('-')
                        ? aadhaarPosted
                        : string.Concat(digits.Substring(0, 4), "-", digits.Substring(4, 4), "-", digits.Substring(8, 4));

                    if (ModelState.ContainsKey(nameof(model.AadhaarNumber)) && ModelState[nameof(model.AadhaarNumber)] != null)
                    {
                        var entry = ModelState[nameof(model.AadhaarNumber)]!;
                        entry.Errors.Clear();
                        entry.RawValue = model.AadhaarNumber;
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                model.Categories = _context.Categories.ToList()
                    .Select(x => new CategoryViewModel
                    {
                        CategoryId = x.CategoryId,
                        CategoryName = x.CategoryName
                    }).ToList();

                return View(model);
            }

            var user = _context.AppUsers.FirstOrDefault(x => x.UserId == userId);
            var provider = _context.ProviderProfiles.FirstOrDefault(x => x.UserId == userId);

            if (user == null) return NotFound();

            // USER UPDATE
            user.FullName = model.FullName;
            user.PhoneNumber = model.PhoneNumber;
            user.Address = model.Address;

            if (model.ImageFile != null)
            {
                string fileName = Guid.NewGuid() + Path.GetExtension(model.ImageFile.FileName);
                string path = Path.Combine("wwwroot/ProfileImages", fileName);

                using (var fs = new FileStream(path, FileMode.Create))
                {
                    model.ImageFile.CopyTo(fs);
                }

                user.ProfileImage = fileName;
            }

            if (provider == null)
            {
                provider = new ProviderProfile
                {
                    UserId = (int)userId
                };
                _context.ProviderProfiles.Add(provider);
            }

            provider.ExperienceYears = model.ExperienceYears;
            provider.Skills = model.Skills;
            provider.AadhaarNumber = model.AadhaarNumber;

            _context.SaveChanges();

            // REMOVE OLD
            var old = _context.ProviderServices
                .Where(x => x.ProviderId == provider.ProviderId);

            _context.ProviderServices.RemoveRange(old);

            // ADD NEW (SAFE + WITH IsActive)
            if (string.IsNullOrEmpty(SelectedServicesJson))
            {
                ModelState.AddModelError("", "Please select at least one service.");
                model.Categories = _context.Categories.ToList()
                    .Select(x => new CategoryViewModel
                    {
                        CategoryId = x.CategoryId,
                        CategoryName = x.CategoryName
                    }).ToList();

                return View(model);
            }

            if (!string.IsNullOrEmpty(SelectedServicesJson))
            {
                var services = System.Text.Json.JsonSerializer
                    .Deserialize<List<ServiceSelection>>(SelectedServicesJson,
                        new System.Text.Json.JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                if (services != null)
                {
                    foreach (var s in services)
                    {
                        if (!_context.Services.Any(x => x.ServiceId == s.ServiceId))
                            continue;

                        _context.ProviderServices.Add(new ProviderService
                        {
                            ProviderId = provider.ProviderId,
                            ServiceId = s.ServiceId,
                            IsActive = s.IsActive   
                        });
                    }
                }
            }

            _context.SaveChanges();

            return RedirectToAction("Profile");
        }

        [HttpGet]
        public JsonResult GetServicesByCategory(int categoryId)
        {
            LoadNotifications();
            var services = _context.Services
                .Where(x => x.CategoryId == categoryId)
                .Select(x => new
                {
                    serviceId = x.ServiceId,
                    serviceName = x.ServiceName
                })
                .ToList();

            return Json(services);
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmServiceCompleted(int bookingId, bool isConfirmed)
        {
            LoadNotifications();

            var userId = HttpContext.Session.GetInt32("UserId");

            if (!userId.HasValue)
                return Json(new { success = false, message = "Login required" });

            var booking = _context.Bookings
                .FirstOrDefault(x => x.BookingId == bookingId && x.UserId == userId);

            if (booking == null)
                return Json(new { success = false, message = "Booking not found" });

            // =========================
            // CUSTOMER CONFIRMS SERVICE
            // =========================

            if (isConfirmed)
            {
                BookingService.Models.Enums.BookingStatus previousStatus = booking.BookingStatusEnum ?? BookingService.Models.Enums.BookingStatus.Pending;
                var targetStatus = BookingService.Models.Enums.BookingStatus.Completed;

                BookingService.UI.Services.BookingStateMachine.Validate(
                    previousStatus,
                    targetStatus
                );

                booking.BookingStatus = targetStatus.ToString();

                await _context.SaveChangesAsync();

                // FIND PROVIDER
                var provider = _context.ProviderProfiles
                    .FirstOrDefault(x => x.ProviderId == booking.ProviderId);

                if (provider != null && provider.UserId.HasValue)
                {
                    await _notificationService.SendAsync(
                        provider.UserId.Value,
                        $"Customer confirmed booking #{booking.BookingId}. Payment will be processed."
                    );
                }

                return Json(new
                {
                    success = true,
                    redirect = "/User/PayNow/" + bookingId
                });
            }

            // =========================
            // CUSTOMER RAISES DISPUTE
            // =========================
            var prevStatus = booking.BookingStatusEnum ?? BookingService.Models.Enums.BookingStatus.Pending;
            var disputeTarget = BookingService.Models.Enums.BookingStatus.Dispute;

            BookingService.UI.Services.BookingStateMachine.Validate(prevStatus, disputeTarget);

            booking.BookingStatus = disputeTarget.ToString();
            await _context.SaveChangesAsync();

            var providerDispute = _context.ProviderProfiles
                .FirstOrDefault(x => x.ProviderId == booking.ProviderId);

            if (providerDispute != null && providerDispute.UserId.HasValue)
            {
                await _notificationService.SendAsync(
                    providerDispute.UserId.Value,
                    $"Customer raised dispute for booking #{booking.BookingId}."
                );
            }

            return Json(new
            {
                success = true,
                message = "Complaint raised"
            });
        }

        [HttpPost]
        public IActionResult DeleteService(int serviceId)
        {
            LoadNotifications();
            var userId = HttpContext.Session.GetInt32("UserId");
            var provider = _context.ProviderProfiles.FirstOrDefault(x => x.UserId == userId);

            if (provider == null)
                return RedirectToAction("Profile");

            var item = _context.ProviderServices
                .FirstOrDefault(x => x.ProviderId == provider.ProviderId
                                  && x.ServiceId == serviceId);

            if (item != null)
            {
                _context.ProviderServices.Remove(item);
                _context.SaveChanges();
            }

            return RedirectToAction("Profile");
        }

        public IActionResult GetNotifications()
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (!userId.HasValue)
                return Json(new { success = false });

            var notifications = _context.Notifies
                .Where(x => x.UserId == userId)
                .OrderByDescending(x => x.NotificationDate)
                .Take(20)
                // materialize raw values first, format dates on client-side to avoid EF translation issues
                .Select(x => new
                {
                    x.NotificationId,
                    x.NotificationText,
                    x.IsRead,
                    NotificationDate = x.NotificationDate
                })
                .ToList()
                .Select(x => new
                {
                    x.NotificationId,
                    x.NotificationText,
                    x.IsRead,
                    Date = x.NotificationDate.HasValue ? x.NotificationDate.Value.ToString("dd MMM yyyy HH:mm") : ""
                })
                .ToList();

            var unreadCount = _context.Notifies
                .Count(x => x.UserId == userId && x.IsRead == false);

            // Also compute pending booking requests that were sent to providers for services
            // offered by this provider. These are bookings with status SentToProviders and
            // whose ServiceId matches one of the provider's services.
            var provider = _context.ProviderProfiles.FirstOrDefault(p => p.UserId == userId.Value);

            int pendingRequestsCount = 0;
            List<object> pendingRequests = new List<object>();

            if (provider != null)
            {
                var serviceIds = _context.ProviderServices
                    .Where(ps => ps.ProviderId == provider.ProviderId && ps.IsActive == true)
                    .Select(ps => ps.ServiceId)
                    .ToList();

                var pendingBookings = _context.Bookings
                    .Where(b => (b.BookingStatus ?? "") == "SentToProviders" && b.ServiceId.HasValue && serviceIds.Contains(b.ServiceId.Value))
                    .Include(b => b.User)
                    .OrderByDescending(b => b.BookingDate)
                    .Take(10)
                    .ToList();

                pendingRequestsCount = pendingBookings.Count;

                pendingRequests = pendingBookings.Select(b => new
                {
                    bookingId = b.BookingId,
                    customerName = b.User != null ? b.User.FullName : "Customer",
                    date = b.BookingDate.HasValue ? b.BookingDate.Value.ToString("dd MMM yyyy hh:mm") : ""
                }).ToList<object>();
            }

            return Json(new { notifications, unreadCount, pendingRequestsCount, pendingRequests });
        }



        private void LoadNotifications()
        {
            
            var userId = HttpContext.Session.GetInt32("UserId");

            if (userId != null)
            {
                var count = _context.Notifies
                    .Count(x => x.UserId == userId && x.IsRead == false);

                ViewBag.NotificationCount = count;
            }
        }




        // Notifications are centralized in NotificationService

        public IActionResult ChatInboxView(int bookingId)
        {
            var messages = _context.ChatMessages
                .Where(x => x.BookingId == bookingId)
                .OrderBy(x => x.SentDate)
                .ToList();

            return View(messages);
        }


        public async Task SendBookingUpdate(int userId, string message)
        {
            await _hub.Clients.User(userId.ToString())
                .SendAsync("ReceiveBookingUpdate", message);
        }

        public async Task AutoCancelExpiredBookings()
        {
            var expired = _context.Bookings
                .Where(x => (x.BookingStatus ?? "") == BookingStatus.Pending.ToString()
                         && x.ServiceDate < DateTime.Now.AddHours(-24))
                .ToList();

            foreach (var b in expired)
            {
                b.BookingStatus = BookingStatus.Cancelled.ToString();
            }

            await _context.SaveChangesAsync();
        }

        [HttpGet]
        public IActionResult DownloadInvoice(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");

            if (!userId.HasValue)
                return RedirectToAction("Login", "Auth");

            // find provider profile for current user
            var provider = _context.ProviderProfiles.FirstOrDefault(p => p.UserId == userId.Value);

            if (provider == null)
                return RedirectToAction("Dashboard");

            var booking = _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Service)
                .FirstOrDefault(b => b.BookingId == id && b.ProviderId == provider.ProviderId);

            if (booking == null)
            {
                TempData["Error"] = "Booking not found or you are not authorized.";
                return RedirectToAction("BookingRequests");
            }

            using var ms = new System.IO.MemoryStream();
            var writer = new PdfWriter(ms);
            var pdf = new PdfDocument(writer);
            var doc = new Document(pdf, iText.Kernel.Geom.PageSize.A4);

            doc.Add(new Paragraph($"Invoice - Booking #{booking.BookingId}").SetFontSize(16));
            doc.Add(new Paragraph($"Date: {DateTime.Now:dd MMM yyyy}") );
            doc.Add(new Paragraph(" "));

            doc.Add(new Paragraph("Customer:"));
            doc.Add(new Paragraph(booking.User?.FullName ?? ""));
            doc.Add(new Paragraph(booking.User?.PhoneNumber ?? ""));
            doc.Add(new Paragraph(" "));

            doc.Add(new Paragraph("Service:"));
            doc.Add(new Paragraph(booking.Service?.ServiceName ?? ""));
            doc.Add(new Paragraph($"Amount: ₹{booking.TotalAmount ?? 0:0.00}"));

            doc.Add(new Paragraph(" "));
            doc.Add(new Paragraph("Thank you."));

            doc.Close();

            var bytes = ms.ToArray();
            return File(bytes, "application/pdf", $"Invoice_Booking_{booking.BookingId}.pdf");
        }


    }
}