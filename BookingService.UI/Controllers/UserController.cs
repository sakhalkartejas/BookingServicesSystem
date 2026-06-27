using BookingService.DAL;
using BookingService.DAL.Interfaces;
using BookingService.Models;
using BookingService.Models.Models;
using BookingService.Models.ViewModels;
using BookingService.Services;
using BookingService.UI.Hubs;
using BookingService.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;

public class UserController : Controller
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly IBookingRepository _bookingRepository;
    private readonly IUserDashboardRepository _dashboardRepository;
    private readonly IServiceRepository _serviceRepository;
    private readonly EmailService _emailService;
    private readonly AppDbContext _context;
    private readonly NotificationService _notificationService;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly IHubContext<BookingService.UI.Hubs.ChatHub> _chatHubContext;
    private readonly IHubContext<BookingService.UI.Hubs.SendLocationHub> _sendLocationHub;
    private readonly Microsoft.Extensions.Logging.ILogger<UserController> _logger;

    public UserController(
     IBookingRepository bookingRepository,
     IUserDashboardRepository dashboardRepository,
     IServiceRepository serviceRepository,
     ICategoryRepository categoryRepository,
     EmailService emailService,
     NotificationService notificationService,
     AppDbContext context,
     IHubContext<NotificationHub> hubContext,
     IHubContext<BookingService.UI.Hubs.ChatHub> chatHubContext,
     IHubContext<BookingService.UI.Hubs.SendLocationHub> sendLocationHub,
     Microsoft.Extensions.Logging.ILogger<UserController> logger)
    {
        _bookingRepository = bookingRepository;
        _dashboardRepository = dashboardRepository;
        _serviceRepository = serviceRepository;
        _categoryRepository = categoryRepository;
        _emailService = emailService;
        _notificationService = notificationService;
        _context = context;
        _hubContext = hubContext;
        _chatHubContext = chatHubContext;
        _sendLocationHub = sendLocationHub;
        _logger = logger;
    }

    // =====================================================
    // REBOOK (from an existing booking) - prepopulate BookService form
    // =====================================================
    [HttpGet]
    public IActionResult Rebook(int bookingId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        var booking = _context.Bookings
            .Include(b => b.Service)
            .FirstOrDefault(b => b.BookingId == bookingId && b.UserId == userId.Value);

        if (booking == null)
        {
            TempData["Error"] = "Booking not found.";
            return RedirectToAction("Bookings");
        }

        // Create a BookServiceViewModel from either the included Service entity or via repository
        BookingService.Models.ViewModels.BookServiceViewModel? serviceVm = null;

        if (booking.Service != null)
        {
            serviceVm = new BookingService.Models.ViewModels.BookServiceViewModel
            {
                ServiceId = booking.Service.ServiceId,
                ServiceName = booking.Service.ServiceName ?? string.Empty,
                UnitPrice = booking.Service.Price ?? 0m,
                ServiceDate = booking.ServiceDate ?? DateTime.Today
            };
        }
        else
        {
            serviceVm = _serviceRepository.GetServiceById(booking.ServiceId ?? 0);
        }

        if (serviceVm == null)
        {
            TempData["Error"] = "Service not found.";
            return RedirectToAction("Dashboard");
        }

        var user = _dashboardRepository.GetUserById(userId.Value);

        var activeCoupons = _context.CouponMasters
            .Where(x => x.IsActive == true && x.ExpiryDate >= DateTime.Now)
            .ToList();

        var bestCoupon = activeCoupons.OrderByDescending(x => x.DiscountPercent).FirstOrDefault();

        decimal servicePrice = serviceVm.UnitPrice;
        decimal discount = 0m;
        decimal discountPercent = 0m;
        decimal finalAmount = servicePrice;

        if (bestCoupon != null && bestCoupon.DiscountPercent.HasValue)
        {
            discountPercent = bestCoupon.DiscountPercent.Value;
            discount = servicePrice * discountPercent / 100m;
            finalAmount = servicePrice - discount;
        }

        var model = new BookingService.Models.ViewModels.BookServiceViewModel
        {
            ServiceId = serviceVm.ServiceId,
            ServiceName = serviceVm.ServiceName ?? string.Empty,
            UnitPrice = serviceVm.UnitPrice,

            UserName = user?.FullName ?? string.Empty,
            PhoneNumber = user?.PhoneNumber ?? string.Empty,

            // Booking does not store quantity; default to 1
            Quantity = 1,

            AppliedCouponCode = bestCoupon?.CouponCode ?? string.Empty,
            DiscountPercent = discountPercent,
            DiscountAmount = discount,
            FinalAmount = finalAmount,
            TotalAmount = finalAmount,

            ServiceDate = booking.ServiceDate ?? serviceVm.ServiceDate,
            ServiceTime = booking.ServiceTime ?? string.Empty,
            Address = booking.BookingAddress ?? (user?.Address ?? string.Empty)
        };

        return View("BookService", model);
    }

    public override void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId.HasValue)
        {
            ViewBag.NotificationCount = _context.Notifies.Count(x => x.UserId == userId.Value && x.IsRead == false);
        }

        base.OnActionExecuting(context);
    }



    public IActionResult Dashboard()
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        var model = _dashboardRepository.GetDashboard(userId.Value);

        model.Categories = _categoryRepository.GetAllCategories().ToList();

        // Check whether the user's profile appears incomplete and notify the view
        try
        {
            var user = _dashboardRepository.GetUserById(userId.Value);
            ViewBag.ProfileIncomplete = string.IsNullOrWhiteSpace(user.FullName)
                || string.IsNullOrWhiteSpace(user.PhoneNumber)
                || string.IsNullOrWhiteSpace(user.Address);
        }
        catch
        {
            // If user can't be loaded for any reason, do not block the dashboard
            ViewBag.ProfileIncomplete = false;
        }

        return View(model);
    }

    public IActionResult Categories()
    {
        var categories = _categoryRepository.GetAllCategories();
        return View(categories);
    }

    public IActionResult ServicesByCategory(int id)
    {
        var services = _serviceRepository.GetServicesByCategory(id);

        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId.HasValue)
        {
            var wishlistIds = _context.Wishlists
                .Where(x => x.UserId == userId.Value)
                .Select(x => x.ServiceId)
                .ToList();

            foreach (var service in services)
            {
                service.IsWishlisted =
                    wishlistIds.Contains(service.ServiceId);
            }
        }

        return View(services);
    }

    // =====================================================
    // BOOK SERVICE (GET)
    // =====================================================
    [HttpGet]
    public IActionResult BookService(int id)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        var user = _context.AppUsers
            .FirstOrDefault(x => x.UserId == userId.Value);

        var service = _serviceRepository
            .GetServiceById(id);

        if (service == null)
        {
            TempData["Error"] = "Service not found.";
            return RedirectToAction("ServicesByCategory");
        }

        // ======================================
        // GET ACTIVE COUPONS
        // ======================================
        var activeCoupons = _context.CouponMasters
            .Where(x =>
                x.IsActive == true &&
                x.ExpiryDate >= DateTime.Now)
            .ToList();

        // ======================================
        // BEST COUPON (MAX DISCOUNT)
        // ======================================
        var bestCoupon = activeCoupons
            .OrderByDescending(x => x.DiscountPercent)
            .FirstOrDefault();

        decimal servicePrice = service.UnitPrice;

        decimal discount = 0m;
        decimal discountPercent = 0m;
        decimal finalAmount = servicePrice;

        if (bestCoupon != null && bestCoupon.DiscountPercent.HasValue)
        {
            discountPercent = bestCoupon.DiscountPercent.Value;
            discount =
                servicePrice *
                discountPercent
                / 100m;

            finalAmount =
                servicePrice - discount;
        }

        // ======================================
        // VIEW MODEL
        // ======================================
        var model = new BookServiceViewModel
        {
            ServiceId = id,
            ServiceName = service.ServiceName ?? "",
            UnitPrice = service.UnitPrice,

            UserName = user?.FullName ?? "",
            PhoneNumber = user?.PhoneNumber ?? "",

            Quantity = 1,

            // COUPON
            AppliedCouponCode =
                bestCoupon?.CouponCode ?? "",

            DiscountPercent =
                discountPercent,

            DiscountAmount =
                discount,

            FinalAmount =
                finalAmount,

            TotalAmount =
                finalAmount
            ,
            Address = user?.Address ?? string.Empty
        };

        return View(model);
    }


    // =====================================================
    // BOOK SERVICE (POST)
    // =====================================================
    [HttpPost]
    public IActionResult BookService(BookServiceViewModel model)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        try
        {
            if (model == null)
            {
                TempData["Error"] = "Invalid request.";
                return RedirectToAction("Dashboard");
            }

            // Recalculate totals on server using authoritative service price (do not trust client values)
            var service = _serviceRepository.GetServiceById(model.ServiceId);
            if (service == null)
            {
                TempData["Error"] = "Service not found.";
                return View(model);
            }

            model.UnitPrice = service.UnitPrice;
            if (model.Quantity <= 0) model.Quantity = 1;

            var subtotal = model.UnitPrice * model.Quantity;

            decimal discount = 0m;
            decimal discountPercent = 0m;

            if (!string.IsNullOrWhiteSpace(model.AppliedCouponCode))
            {
                var coupon = _context.CouponMasters
                    .FirstOrDefault(c => c.CouponCode == model.AppliedCouponCode && c.IsActive == true && c.ExpiryDate >= DateTime.Now);

                if (coupon != null && coupon.DiscountPercent.HasValue)
                {
                    discountPercent = coupon.DiscountPercent.Value;
                    discount = subtotal * discountPercent / 100m;
                    model.CouponId = coupon.CouponId;
                }
            }

            model.DiscountPercent = discountPercent;
            model.DiscountAmount = discount;
            model.FinalAmount = subtotal - discount;
            model.TotalAmount = model.FinalAmount;

            // ======================================
            // CREATE BOOKING
            // ======================================
            var bookingId =
                _bookingRepository.CreateBooking(
                    userId.Value,
                    model
                );

            if (bookingId <= 0)
            {
                TempData["Error"] =
                    "Booking failed.";

                return View(model);
            }

            // ======================================
            // CREATE OTP
            // ======================================
            var otp =
                _bookingRepository
                .CreateBookingOtp(userId.Value);

            var user =
                _dashboardRepository
                .GetUserById(userId.Value);

            if (user != null &&
                !string.IsNullOrEmpty(user.Email) &&
                !string.IsNullOrEmpty(otp))
            {
                _emailService.SendOtp(
                    user.Email,
                    otp
                );
            }

            TempData["Success"] =
                "Booking created. Verify OTP.";

            var redirectUrl =
                Url.Action(
                    nameof(VerifyBookingOtp),
                    new { bookingId }
                );

            // AJAX REQUEST
            if (Request.Headers["X-Requested-With"]
                == "XMLHttpRequest")
            {
                return Json(new
                {
                    success = true,
                    redirectUrl
                });
            }

            return Redirect(redirectUrl!);
        }
        catch (Exception ex)
        {
            TempData["Error"] =
                "Booking failed: " + ex.Message;

            return View(model);
        }
    }

    // =====================================================
    // VERIFY BOOKING OTP
    // =====================================================
    [HttpGet]
    public IActionResult VerifyBookingOtp(int bookingId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        if (bookingId <= 0)
        {
            TempData["Error"] = "Invalid booking.";
            return RedirectToAction("Dashboard");
        }

        ViewBag.BookingId = bookingId;

        return View();
    }

    // =====================================================
    // GET USER NOTIFICATIONS (AJAX)
    // =====================================================
    [HttpGet]
    public IActionResult GetNotifications()
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return Json(new { success = false });

        var unreadCount = _context.Notifies
            .Count(x => x.UserId == userId.Value && x.IsRead == false);

        var notifications = _context.Notifies
            .Where(x => x.UserId == userId.Value)
            .OrderByDescending(x => x.NotificationId)
            .Select(x => new
            {
                notificationId = x.NotificationId,
                notificationText = x.NotificationText,
                date = x.NotificationDate.HasValue ? x.NotificationDate.Value.ToString("dd MMM yyyy hh:mm tt") : "",
                isRead = x.IsRead ?? false
            })
            .Take(50)
            .ToList();

        return Json(new { success = true, unreadCount, notifications });
    }

    // =====================================================
    // MARK NOTIFICATION AS READ
    // =====================================================
    [HttpPost]
    public IActionResult MarkNotificationAsRead(int notificationId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return Json(new { success = false, message = "Unauthorized" });

        var notif = _context.Notifies.FirstOrDefault(x => x.NotificationId == notificationId && x.UserId == userId.Value);

        if (notif == null)
            return Json(new { success = false, message = "Notification not found" });

        notif.IsRead = true;
        _context.SaveChanges();

        return Json(new { success = true });
    }

    [HttpPost]
    public async Task<IActionResult> VerifyBookingOtp(int bookingId, string otp)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        // verify using the user's id
        var result = _bookingRepository.VerifyBookingOtp(userId.Value, otp);

        if (!result)
        {
            TempData["Error"] = "Invalid OTP";
            return RedirectToAction(nameof(VerifyBookingOtp), new { bookingId });
        }

        // mark booking as sent to providers
        _bookingRepository.SendToProviders(bookingId);

        // Notify providers who offer this service
        try
        {
            var booking = _context.Bookings
                .FirstOrDefault(b => b.BookingId == bookingId);

            if (booking != null && booking.ServiceId.HasValue)
            {
                var serviceId = booking.ServiceId.Value;

                // Only notify providers who offer the service AND are currently marked available
                var providerUserIds = (from ps in _context.ProviderServices
                                       join p in _context.ProviderProfiles on ps.ProviderId equals p.ProviderId
                                       where ps.ServiceId == serviceId
                                             && ps.IsActive == true
                                             && p.UserId.HasValue
                                             && (p.IsAvailable ?? false)select p.UserId!.Value)
                                      .Distinct()
                                      .ToList();

                var serviceName = _context.Services.Where(s => s.ServiceId == serviceId).Select(s => s.ServiceName).FirstOrDefault() ?? "service";

                foreach (var pid in providerUserIds)
                {
                    await _notificationService.SendAsync(pid, $"🔔 New booking request #{booking.BookingId} for {serviceName}");
                }
            }
        }
        catch
        {
            // don't block user flow on notification errors
        }

        TempData["Success"] = "Booking confirmed!";

        return RedirectToAction(nameof(BookingDetails), new { id = bookingId });
    }

    // Resend OTP endpoint used by the VerifyBookingOtp view
    [HttpPost]
    public IActionResult ResendBookingOtp()
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return Unauthorized();

        // create new otp and email it to the user
        _bookingRepository.ResendBookingOtp(userId.Value);

        var user = _dashboardRepository.GetUserById(userId.Value);
        var latest = _bookingRepository.GetLatestBookingOtp(userId.Value);

        if (user != null && !string.IsNullOrEmpty(user.Email) && latest != null && !string.IsNullOrEmpty(latest.Otpcode))
        {
            _emailService.SendOtp(user.Email, latest.Otpcode);
        }

        return Ok();
    }

    // =====================================================
    // RESPOND TO RESCHEDULE REQUEST (AJAX)
    // =====================================================
    [HttpPost]
    public async Task<IActionResult> RespondToReschedule(int bookingId, bool accept)
    {
        var userId = HttpContext.Session.GetInt32("UserId");
        if (!userId.HasValue)
            return Json(new { success = false, message = "Unauthorized" });

        var booking = _context.Bookings.FirstOrDefault(b => b.BookingId == bookingId && b.UserId == userId.Value);
        if (booking == null)
            return Json(new { success = false, message = "Booking not found" });

        if (accept)
        {
            // user chose to reschedule: client will redirect to Rebook page; nothing server-side to change here
            return Json(new { success = true, redirect = Url.Action("Rebook", "User", new { bookingId }) });
        }

        // user declined reschedule -> cancel booking
        booking.BookingStatus = "Cancelled";
        await _context.SaveChangesAsync();

        // notify provider
        var provider = _context.ProviderProfiles.FirstOrDefault(p => p.ProviderId == booking.ProviderId);
        if (provider != null && provider.UserId.HasValue)
        {
            await _notificationService.SendAsync(provider.UserId.Value, $"Booking #{booking.BookingId} was cancelled by customer after reschedule request.");
        }

        return Json(new { success = true, message = "Booking cancelled" });
    }

    // =====================================================
    // USER BOOKINGS LIST
    // =====================================================
    [HttpGet]
    public IActionResult Bookings()
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        var bookings = _bookingRepository.GetUserBookings(userId.Value);

        return View(bookings);
    }

    // =====================================================
    // BOOKING DETAILS
    // =====================================================
    [HttpGet]
    public IActionResult BookingDetails(int id)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        var booking = _bookingRepository.GetBookingDetails(id, userId.Value);

        if (booking == null)
        {
            TempData["Error"] = "Booking not found.";
            return RedirectToAction("Bookings");
        }

        return View(booking);
    }

    // =====================================================
    // PROVIDER MARKS SERVICE COMPLETED
    // =====================================================
    [HttpPost]
    public IActionResult MarkServiceCompleted(int bookingId, int providerId = 0)
    {
        _bookingRepository.MarkServiceCompleted(bookingId, providerId);

        TempData["Success"] = "Service marked as completed by provider.";

        return RedirectToAction("BookingDetails", new { id = bookingId });
    }

    // =====================================================
    // USER CONFIRMS SERVICE COMPLETION (NO OTP NOW)
    // =====================================================
    [HttpPost]
    public IActionResult ConfirmServiceCompleted(
    int bookingId,
    bool isConfirmed = true)
    {
        var userId =
            HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
        {
            return Json(new
            {
                success = false,
                message = "Please login first"
            });
        }

        var booking = _context.Bookings
            .FirstOrDefault(x =>
                x.BookingId == bookingId
                && x.UserId == userId.Value);

        if (booking == null)
        {
            return Json(new
            {
                success = false,
                message = "Booking not found"
            });
        }

        // USER CONFIRMED SERVICE
        if (isConfirmed)
        {
            booking.BookingStatus =
                "Completed";

            _context.SaveChanges();

            return Json(new
            {
                success = true,
                message =
                    "Service confirmed successfully. Proceed to payment."
            });
        }

        // USER REJECTED SERVICE
        booking.BookingStatus =
            "Dispute";

        _context.SaveChanges();

        return Json(new
        {
            success = true,
            message =
                "Issue reported successfully."
        });
    }

    // =====================================================
    // USER SUBMIT COMPLAINT (AJAX)
    // =====================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SubmitComplaint(int bookingId, string complaintText)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
        {
            return Json(new { success = false, message = "Please login first" });
        }

        if (string.IsNullOrWhiteSpace(complaintText))
        {
            return Json(new { success = false, message = "Complaint text cannot be empty" });
        }

        var booking = _context.Bookings.FirstOrDefault(x => x.BookingId == bookingId && x.UserId == userId.Value);

        if (booking == null)
        {
            return Json(new { success = false, message = "Booking not found" });
        }

        try
        {
            var complaint = new Complaint
            {
                BookingId = bookingId,
                UserId = userId.Value,
                ComplaintText = complaintText,
                ComplaintStatus = "Pending",
                ComplaintDate = DateTime.Now
            };

            _context.Complaints.Add(complaint);
            _context.SaveChanges();

            // Notify admins (all users with role 'Admin')
            var adminUserIds = _context.AppUsers.Where(u => u.Role != null && u.Role.ToLower() == "admin").Select(u => u.UserId).ToList();

            foreach (var aid in adminUserIds)
            {
                var notify = new Notify
                {
                    UserId = aid,
                    NotificationText = $"New complaint #{complaint.ComplaintId} reported by user #{userId.Value}",
                    NotificationDate = DateTime.Now,
                    IsRead = false
                };

                _context.Notifies.Add(notify);
            }

            _context.SaveChanges();

            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = "Failed to submit complaint: " + ex.Message });
        }
    }

    // =====================================================
    // PAYMENT PAGE
    // =====================================================
    [HttpGet]
    public IActionResult PayNow(int id)
    {
        var model = _bookingRepository.GetPaymentDetails(id);

        if (model == null)
        {
            TempData["Error"] = "Payment details not found.";
            return RedirectToAction("Bookings");
        }

        return View(model);
    }

  

    // =====================================================
    // USER PAYMENTS LIST
    // =====================================================
    [HttpGet]
    public IActionResult Payments()
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        var payments = _bookingRepository.GetUserPayments(userId.Value);

        return View(payments);
    }

    // =====================================================
    // COMPLETE PAYMENT
    // =====================================================
    [HttpPost]
    public async Task<IActionResult> PayNow(PayNowViewModel model)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        var booking = _context.Bookings
            .FirstOrDefault(x =>
                x.BookingId == model.BookingId &&
                x.UserId == userId);

        if (booking == null)
        {
            TempData["Error"] = "Booking not found.";
            return RedirectToAction("Bookings");
        }

        // =========================
        // 1. CREATE PAYMENT
        // =========================
        var payment = new Payment
        {
            BookingId = booking.BookingId,
            Amount = model.Amount,
            PaymentMethod = model.PaymentMethod,
            PaymentDate = DateTime.Now,
            PaymentStatus = "Paid"
        };

        _context.Payments.Add(payment);

        // =========================
        // 2. UPDATE BOOKING STATUS
        // =========================
        booking.BookingStatus = "Paid";

        _context.SaveChanges();

        // =========================
        // 3. NOTIFY PROVIDER 🔔
        // =========================
        var provider = _context.ProviderProfiles
            .FirstOrDefault(x => x.ProviderId == booking.ProviderId);

        if (provider != null && provider.UserId.HasValue)
        {
            await AddNotification(
            provider.UserId.Value,
             $"💰 Payment received for Booking #{booking.BookingId}"
            );
        }

        TempData["Success"] = "Payment completed successfully.";

        return RedirectToAction("PaymentSuccess",
            new { id = booking.BookingId });
    }


    // =====================================================
    // payment success
    // =====================================================
    public IActionResult PaymentSuccess(int id)
    {
        ViewBag.BookingId = id;
        return View();
    }

    // =====================================================
    // USER REVIEWS
    // =====================================================
    [HttpGet]
    public IActionResult MyReviews()
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        var reviews = _bookingRepository.GetUserReviews(userId.Value);

        return View(reviews);
    }

    [HttpGet]
    public IActionResult AddReview(int bookingId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        // Support booking id coming from route segment (id) or query string (bookingId)
        var requestedBookingId = bookingId;
        if (requestedBookingId <= 0)
        {
            if (RouteData.Values.ContainsKey("id") && int.TryParse(RouteData.Values["id"]?.ToString(), out var rid))
            {
                requestedBookingId = rid;
            }
            else if (Request.Query.ContainsKey("bookingId") && int.TryParse(Request.Query["bookingId"], out var qid))
            {
                requestedBookingId = qid;
            }
        }

        // Load booking directly and determine eligibility here
        var uid = userId.Value;

        var booking = _context.Bookings
            .Include(b => b.Service)
            .Include(b => b.Provider!)
            .ThenInclude(p => p.User)
            .FirstOrDefault(b => b.BookingId == requestedBookingId && b.UserId == uid);

        // Diagnostic logging to help trace why booking might be rejected
        try
        {
            _logger?.LogDebug("AddReview called. SessionUserId={UserId}, RequestedBookingId={BookingId}, BookingFound={BookingFound}", userId, requestedBookingId, booking != null);
        }
        catch { /* swallow logging errors */ }

        if (booking == null)
        {
            TempData["Error"] = "Booking not found.";
            return RedirectToAction("Bookings");
        }

        // check payments for paid status
        var hasPaidPayment = _context.Payments.Any(p => p.BookingId == booking.BookingId && p.PaymentStatus != null && p.PaymentStatus.ToLower() == "paid");

        var status = (booking.BookingStatus ?? string.Empty).ToLowerInvariant();
        bool statusIsEligible = status.Contains("paid") || status.Contains("complete") || status.Contains("confirmed") || status.Contains("servicecompleted") || status.Contains("serviceconfirmed");

        try
        {
            _logger?.LogDebug("Booking status={Status}, HasPaidPayment={HasPaid}", booking.BookingStatus, hasPaidPayment);
        }
        catch { }

        if (!statusIsEligible && !hasPaidPayment)
        {
            TempData["Error"] = "Booking not eligible for review.";
            return RedirectToAction("Bookings");
        }

        // ensure user hasn't already reviewed
        if (_bookingRepository.HasReview(booking.BookingId, uid))
        {
            TempData["Error"] = "You have already reviewed this booking.";
            return RedirectToAction("Bookings");
        }

        var model = new BookingService.Models.ViewModels.ReviewViewModel
        {
            BookingId = booking.BookingId,
            UserId = booking.UserId,
            ProviderId = booking.ProviderId,
            ServiceName = booking.Service?.ServiceName ?? string.Empty,
            ProviderName = booking.Provider?.User?.FullName ?? string.Empty,
            ReviewDate = null,
            Rating = null,
            ReviewText = string.Empty
        };

        return View(model);
    }

    [HttpPost]
    public IActionResult AddReview(ReviewViewModel model)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        if (model == null)
        {
            TempData["Error"] = "Invalid review.";
            return RedirectToAction(nameof(AddReview), new { bookingId = model?.BookingId });
        }

        model.UserId = userId.Value;

        var result = _bookingRepository.AddReview(model);

        if (result)
        {
            TempData["Success"] = "Review submitted successfully!";
            // After successful submission, go to MyReviews so the new review is visible immediately
            return RedirectToAction(nameof(MyReviews));
        }

        TempData["Error"] = "Failed to submit review.";
        return RedirectToAction(nameof(AddReview), new { bookingId = model.BookingId });
    }

    // ============================================
    // MY WISHLIST
    // ============================================

    [HttpGet]
    public IActionResult MyWishlist()
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        var uid = userId.Value;

        var wishlist = _context.Wishlists
            .Where(x => x.UserId == uid)
            .Select(x => new WishlistViewModel
            {
                WishlistId = x.WishlistId,
                ServiceId = x.ServiceId ?? 0,
                ServiceName = x.Service != null ? x.Service.ServiceName ?? string.Empty : string.Empty,
                CategoryName = x.Service != null && x.Service.Category != null ? x.Service.Category.CategoryName ?? string.Empty : string.Empty,
                ServiceImage = x.Service != null ? x.Service.ServiceImage ?? string.Empty : string.Empty,
                Price = x.Service != null ? x.Service.Price : null,
                AddedDate = null
            })
            .ToList();

        return View(wishlist);
    }

    [HttpPost]
    public IActionResult ToggleWishlist(int serviceId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
        {
            return Json(new
            {
                success = false,
                message = "Please login"
            });
        }

        var existing = _context.Wishlists.FirstOrDefault(x =>
            x.UserId == userId.Value &&
            x.ServiceId == serviceId);

        // REMOVE FROM WISHLIST
        if (existing != null)
        {
            _context.Wishlists.Remove(existing);
            _context.SaveChanges();

            return Json(new
            {
                success = true,
                added = false,
                message = "Removed from wishlist"
            });
        }

        // ADD TO WISHLIST
        var wishlist = new Wishlist
        {
            UserId = userId.Value,
            ServiceId = serviceId
        };

        _context.Wishlists.Add(wishlist);
        _context.SaveChanges();

        return Json(new
        {
            success = true,
            added = true,
            message = "Added to wishlist"
        });
    }

    // ============================================
    // ADD TO WISHLIST
    // ============================================

    [HttpPost]
    public IActionResult AddToWishlist(int serviceId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
        {
            return Json(new
            {
                success = false,
                message = "Please login first."
            });
        }

        // Check already exists
        var exists = _context.Wishlists.FirstOrDefault(x =>
            x.UserId == userId.Value &&
            x.ServiceId == serviceId);

        if (exists != null)
        {
            return Json(new
            {
                success = false,
                message = "Already added to wishlist."
            });
        }

        var wishlist = new Wishlist
        {
            UserId = userId.Value,
            ServiceId = serviceId
        };

        _context.Wishlists.Add(wishlist);
        _context.SaveChanges();

        return Json(new
        {
            success = true,
            message = "Added to wishlist ❤️"
        });
    }


    // ============================================
    // REMOVE FROM WISHLIST
    // ============================================

    [HttpPost]
    public IActionResult RemoveFromWishlist(int wishlistId)
    {
        var item = _context.Wishlists
            .FirstOrDefault(x => x.WishlistId == wishlistId);

        if (item == null)
        {
            return Json(new
            {
                success = false,
                message = "Item not found."
            });
        }

        _context.Wishlists.Remove(item);
        _context.SaveChanges();

        return Json(new
        {
            success = true,
            message = "Removed from wishlist"
        });
    }
    [HttpGet]
    public IActionResult Profile()
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        var user = _context.AppUsers.FirstOrDefault(x => x.UserId == userId.Value);

        if (user == null)
        {
            TempData["Error"] = "User not found";
            return RedirectToAction("Dashboard");
        }

        var model = new UserProfileViewModel
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber ?? "",
            Address = user.Address,
            ProfileImage = user.ProfileImage
        };

        return View(model);
    }

    [HttpGet]
    public IActionResult EditProfile()
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        var user = _context.AppUsers.FirstOrDefault(x => x.UserId == userId.Value);

        if (user == null)
            return RedirectToAction("Dashboard");

        var model = new UserProfileViewModel
        {
            UserId = user.UserId,
            FullName = user.FullName,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber ?? "",
            Address = user.Address,
            ProfileImage = user.ProfileImage
        };

        return View(model);
    }

    [HttpPost]
    public IActionResult EditProfile(UserProfileViewModel model)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        var user = _context.AppUsers
            .FirstOrDefault(x => x.UserId == userId.Value);

        if (user == null)
        {
            TempData["Error"] = "User not found";
            return RedirectToAction("Dashboard");
        }

        try
        {
            user.FullName = model.FullName;
            user.Email = model.Email;
            user.PhoneNumber = model.PhoneNumber;
            user.Address = model.Address;

            // ==========================
            // PROFILE IMAGE UPLOAD
            // ==========================
            if (model.ImageFile != null)
            {
                string folderPath = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot/ProfileImages"
                );

                // create folder if not exists
                if (!Directory.Exists(folderPath))
                {
                    Directory.CreateDirectory(folderPath);
                }

                // unique image name
                string fileName =
                    Guid.NewGuid().ToString()
                    + Path.GetExtension(model.ImageFile.FileName);

                string filePath = Path.Combine(folderPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    model.ImageFile.CopyTo(stream);
                }

                // delete old image
                if (!string.IsNullOrEmpty(user.ProfileImage))
                {
                    string oldImage = Path.Combine(
                        folderPath,
                        user.ProfileImage
                    );

                    if (System.IO.File.Exists(oldImage))
                    {
                        System.IO.File.Delete(oldImage);
                    }
                }

                user.ProfileImage = fileName;
            }

            _context.SaveChanges();

            TempData["Success"] = "Profile updated successfully";

            return RedirectToAction("Profile");
        }
        catch (Exception ex)
        {
            TempData["Error"] = ex.Message;
            return View(model);
        }
    }

    [HttpGet]
    public IActionResult MyCoupons()
    {
        var coupons = _context.CouponMasters
            .Select(x => new UserCouponViewModel
            {
                CouponId = x.CouponId,
                CouponCode = x.CouponCode ?? "",
                DiscountPercent = x.DiscountPercent ?? 0m,
                ExpiryDate = x.ExpiryDate,
                IsExpired =
                    x.IsActive != true ||
                    (x.ExpiryDate ?? DateTime.MaxValue) < DateTime.Now
            })
            .ToList();

        return View(coupons);
    }

    [HttpGet]
    public IActionResult Search(string keyword)
    {
        var categories = _context.Categories
            .Where(x => x.CategoryName.Contains(keyword))
            .Select(x => new {
                id = x.CategoryId,
                name = x.CategoryName,
                image = x.CategoryImage
            })
            .ToList();

        var services = _context.Services
            .Where(x => x.ServiceName.Contains(keyword))
            .Select(x => new {
                id = x.ServiceId,
                name = x.ServiceName,
                image = x.ServiceImage
            })
            .ToList();

        return Json(new { categories, services });
    }

    [HttpPost]
    public async Task<IActionResult> PaymentSuccess(int bookingId, decimal amount)
    {
        var booking = _context.Bookings.FirstOrDefault(x => x.BookingId == bookingId);

        if (booking == null)
            return Json(new { success = false });

        // 1. Mark booking as paid
        booking.BookingStatus = "Paid";

        // 2. Save payment record (if you have Payments table)
        _context.Payments.Add(new Payment
        {
            BookingId = bookingId,
            Amount = amount,
            PaymentStatus = "Paid",
            PaymentDate = DateTime.Now
        });

        _context.SaveChanges();

        // 3. FIND PROVIDER
        var provider = _context.ProviderProfiles
            .FirstOrDefault(x => x.ProviderId == booking.ProviderId);

        if (provider != null && provider.UserId.HasValue)
        {
            await AddNotification(
                provider.UserId.Value,
                $"💰 Payment received for booking #{booking.BookingId}"
            );
        }

        return Json(new
        {
            success = true,
            message = "Payment successful"
        });
    }

    private async Task AddNotification(int userId, string message)
    {
        var notification = new Notify
        {
            UserId = userId,
            NotificationText = message,
            NotificationDate = DateTime.Now,
            IsRead = false
        };

        _context.Notifies.Add(notification);
        await _context.SaveChangesAsync();

        await _hubContext.Clients.User(userId.ToString())
            .SendAsync("ReceiveNotification", new
            {
                notification.NotificationText,
                notification.NotificationDate
            });
    }

    public IActionResult Chat(int bookingId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        // support route id or query param like other actions
        var requestedBookingId = bookingId;
        if (requestedBookingId <= 0)
        {
            if (RouteData.Values.ContainsKey("id") && int.TryParse(RouteData.Values["id"]?.ToString(), out var rid))
            {
                requestedBookingId = rid;
            }
            else if (Request.Query.ContainsKey("bookingId") && int.TryParse(Request.Query["bookingId"], out var qid))
            {
                requestedBookingId = qid;
            }
        }

        var booking = _context.Bookings.FirstOrDefault(x => x.BookingId == requestedBookingId);

        if (booking == null)
            return RedirectToAction("Bookings");

        ViewBag.BookingId = requestedBookingId;
        ViewBag.UserId = userId.Value;
        ViewBag.ProviderId = booking.ProviderId ?? 0;

        // unread messages for this user in this booking
            try
            {
                ViewBag.UnreadChats = _context.ChatMessages.Count(x => x.BookingId == requestedBookingId && x.ReceiverId == userId.Value && x.IsRead == false);
            }
        catch
        {
            ViewBag.UnreadChats = 0;
        }

        return View();
    }

    [HttpGet]
    public IActionResult LoadMessages(int bookingId)
    {
        var messages = _context.ChatMessages
            .Where(x => x.BookingId == bookingId)
            .OrderBy(x => x.SentDate)
            .Select(x => new
            {
                senderId = x.SenderId,
                receiverId = x.ReceiverId,
                messageText = x.MessageText,
            time = x.SentDate.HasValue
                    ? x.SentDate.Value.ToString("hh:mm tt")
                    : ""
            })
            .ToList();

        return Json(messages);
    }

    [HttpPost]
    public async Task<IActionResult> SendMessage(int bookingId, int receiverId, string message)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return Json(new { success = false });

        // Normalize receiverId: client may send a provider.ProfileId instead of the AppUser.UserId.
        // Ensure the ReceiverId refers to an existing AppUser to satisfy FK constraint.
        int actualReceiverId = receiverId;

        bool receiverExists = _context.AppUsers.Any(u => u.UserId == actualReceiverId);

        if (!receiverExists)
        {
            // Try mapping provider profile id -> provider user id
            var prov = _context.ProviderProfiles.FirstOrDefault(p => p.ProviderId == receiverId);
            if (prov != null && prov.UserId.HasValue)
            {
                actualReceiverId = prov.UserId.Value;
                receiverExists = _context.AppUsers.Any(u => u.UserId == actualReceiverId);
            }
        }

        if (!receiverExists)
        {
            _logger?.LogWarning("Attempted to send chat message but receiver not found. BookingId={BookingId} ReceiverProvided={ReceiverProvided}", bookingId, receiverId);
            return Json(new { success = false, message = "Receiver not found" });
        }

        var chat = new ChatMessage
        {
            BookingId = bookingId,
            SenderId = userId.Value,
            ReceiverId = actualReceiverId,
            MessageText = message,
            SentDate = DateTime.Now
        };

        _context.ChatMessages.Add(chat);
        await _context.SaveChangesAsync();

        // REAL TIME PUSH (SignalR) - send to receiver only (sender appends locally)
        await _chatHubContext.Clients.User(actualReceiverId.ToString())
            .SendAsync("ReceiveMessage", new
            {
                senderId = userId.Value,
                receiverId = actualReceiverId,
                messageText = message,
                time = chat.SentDate?.ToString("hh:mm tt")
            });

        // also persist a notification for the receiver (use resolved AppUser id)
        try
        {
            await _notificationService.SendAsync(actualReceiverId, $"🔔 New message (Booking #{bookingId})");
        }
        catch
        {
            // ignore notification failures
        }

        return Json(new { success = true });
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

    //-- user live location --//
    [HttpGet]
    public IActionResult TrackProvider(int bookingId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (userId == null)
            return RedirectToAction("Login", "Auth");

        var uid = userId.Value;

        var booking = _context.Bookings
            .Include(x => x.Provider!)
                .ThenInclude(x => x.User)
            .Include(x => x.Service)
            .FirstOrDefault(x =>
                x.BookingId == bookingId
                && x.UserId == uid);

        if (booking == null)
            return RedirectToAction("MyBookings");

        var providerLocation =
            _context.ProviderLiveLocations
            .FirstOrDefault(x =>
                x.ProviderId ==
                booking.ProviderId);

        var userLocation =
            _context.UserLiveLocations
            .FirstOrDefault(x =>
                x.UserId == uid);

        var model =
            new UserProviderTrackingViewModel
            {
                BookingId = booking.BookingId,

                ProviderId =
                    booking.ProviderId ?? 0,

                ProviderName =
                    booking.Provider?.User?.FullName
                    ?? "Provider",

                ServiceName =
                    booking.Service?.ServiceName
                    ?? "",

                ProviderLatitude =
                    providerLocation?.Latitude ?? 0,

                ProviderLongitude =
                    providerLocation?.Longitude ?? 0,

                UserLatitude =
                    userLocation?.Latitude ?? 0,

                UserLongitude =
                    userLocation?.Longitude ?? 0
            };

        return View(model);
    }

    [HttpGet]
    public IActionResult GetProviderLiveLocation(int bookingId)
    {
        var booking = _context.Bookings
            .FirstOrDefault(x => x.BookingId == bookingId);

        if (booking == null)
        {
            return Json(new
            {
                success = false
            });
        }

        var providerLocation =
            _context.ProviderLiveLocations
            .FirstOrDefault(x =>
                x.ProviderId ==
                booking.ProviderId);

        if (providerLocation == null)
        {
            return Json(new
            {
                success = false
            });
        }

        return Json(new
        {
            success = true,
            latitude = providerLocation.Latitude,
            longitude = providerLocation.Longitude,
            updated =
                providerLocation.UpdatedTime?
                .ToString("hh:mm tt")
        });
    }

    // Save user's live location (called from client periodically)
    [HttpPost]
    public async Task<IActionResult> UpdateUserLocation(decimal lat, decimal lng, int? bookingId)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return Json(new { success = false });

        var location = _context.UserLiveLocations.FirstOrDefault(x => x.UserId == userId.Value);

        if (location == null)
        {
            location = new BookingService.Models.Models.UserLiveLocation
            {
                UserId = userId.Value,
                Latitude = lat,
                Longitude = lng,
                UpdatedTime = DateTime.Now
            };

            _context.UserLiveLocations.Add(location);
        }
        else
        {
            location.Latitude = lat;
            location.Longitude = lng;
            location.UpdatedTime = DateTime.Now;
        }

        await _context.SaveChangesAsync();

        // If bookingId provided, broadcast to group so provider listening in that booking receives update
        if (bookingId.HasValue)
        {
            try
            {
                await _sendLocationHub.Clients.Group(bookingId.Value.ToString())
                    .SendAsync("ReceiveLocation", new { lat, lng, role = "user" });
            }
            catch { /* do not fail user update for broadcast errors */ }
        }

        return Json(new { success = true });
    }

    // =====================================================
    // DOWNLOAD INVOICE
    // =====================================================
    [HttpGet]
    public IActionResult DownloadInvoice(int id)
    {
        var userId = HttpContext.Session.GetInt32("UserId");

        if (!userId.HasValue)
            return RedirectToAction("Login", "Auth");

        var booking = _context.Bookings
            .Include(b => b.User)
            .Include(b => b.Service)
            .FirstOrDefault(b => b.BookingId == id && b.UserId == userId.Value);

        if (booking == null)
        {
            TempData["Error"] = "Booking not found or you are not authorized.";
            return RedirectToAction("Bookings");
        }

        // create invoice bytes using iText
        using var ms = new System.IO.MemoryStream();
        var writer = new PdfWriter(ms);
        var pdf = new PdfDocument(writer);
        var doc = new Document(pdf, iText.Kernel.Geom.PageSize.A4);

        doc.Add(new Paragraph($"Invoice - Booking #{booking.BookingId}").SetFontSize(16));
        doc.Add(new Paragraph($"Date: {DateTime.Now:dd MMM yyyy}") );
        doc.Add(new Paragraph(" "));

        doc.Add(new Paragraph("User:"));
        doc.Add(new Paragraph(booking.User?.FullName ?? ""));
        doc.Add(new Paragraph(booking.User?.PhoneNumber ?? ""));
        doc.Add(new Paragraph(" "));

        doc.Add(new Paragraph("Service:"));
        doc.Add(new Paragraph(booking.Service?.ServiceName ?? ""));
        doc.Add(new Paragraph($"Amount: ₹{booking.TotalAmount ?? 0:0.00}"));

        doc.Add(new Paragraph(" "));
        doc.Add(new Paragraph("Thank you for your payment."));

        doc.Close();

        var bytes = ms.ToArray();
        return File(bytes, "application/pdf", $"Invoice_Booking_{booking.BookingId}.pdf");
    }
}
