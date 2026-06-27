using BookingService.DAL.Interfaces;
using BookingService.Models;
using BookingService.Models.ViewModels;
using BookingService.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BookingService.UI.Controllers
{
    public class UserController : Controller
    {
        private readonly IUserDashboardRepository _dashboardRepository;
        private readonly ICategoryRepository _categoryRepository;
        private readonly IBookingRepository _bookingRepository;
        private readonly IServiceRepository _serviceRepository;
        private readonly EmailService _emailService;

        public UserController(
            IUserDashboardRepository dashboardRepository,
            ICategoryRepository categoryRepository,
            IBookingRepository bookingRepository,
            IServiceRepository serviceRepository,
            EmailService emailService)
        {
            _dashboardRepository = dashboardRepository;
            _category_repository = categoryRepository; // keep naming consistent
            _bookingRepository = bookingRepository;
            _serviceRepository = serviceRepository;
            _emailService = emailService;
        }

        // DASHBOARD
        public IActionResult Dashboard()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login", "Auth");

            var user = _dashboardRepository.GetUserById(userId.Value);
            if (user == null) return RedirectToAction("Login", "Auth");

            var model = new UserDashboardViewModel
            {
                FullName = user.FullName,
                TotalBookings = _dashboardRepository.GetTotalBookings(userId.Value),
                ActiveBookings = _dashboardRepository.GetActiveBookingsCount(userId.Value),
                PendingPayments = _dashboard_repository.GetPendingPayments(userId.Value)
            };

            ViewBag.Categories = _categoryRepository.GetAllCategories();
            return View(model);
        }

        // CATEGORIES
        public IActionResult Categories()
        {
            var categories = _category_repository.GetAllCategories() ?? new List<Category>();
            return View(categories);
        }

        // SERVICES BY CATEGORY
        public IActionResult ServicesByCategory(int id)
        {
            var services = _service_repository.GetServicesByCategory(id) ?? new List<ServiceViewModel>();
            return View(services);
        }

        // BOOK SERVICE (GET)
        [HttpGet]
        public IActionResult BookService(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login", "Auth");

            var service = _service_repository.GetServiceById(id);
            if (service == null)
            {
                TempData["Error"] = "Service not found.";
                return RedirectToAction("Categories");
            }

            var user = _dashboard_repository.GetUserById(userId.Value);

            var model = new BookServiceViewModel
            {
                ServiceId = service.ServiceId,
                ServiceName = service.ServiceName,
                UnitPrice = service.UnitPrice,
                Quantity = 1,
                TotalAmount = service.UnitPrice,
                UserName = user?.FullName ?? string.Empty,
                PhoneNumber = user?.PhoneNumber ?? string.Empty,
                ServiceDate = DateTime.Today
            };

            return View(model);
        }

        // BOOK SERVICE (POST)
        [HttpPost]
        public IActionResult BookService(BookServiceViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) { TempData["Error"] = "Session expired"; return RedirectToAction("Login", "Auth"); }

            model.TotalAmount = model.UnitPrice * model.Quantity;

            if (!ModelState.IsValid)
            {
                var service = _service_repository.GetServiceById(model.ServiceId);
                var user = _dashboard_repository.GetUserById(userId.Value);

                model.ServiceName = service?.ServiceName ?? string.Empty;
                model.UnitPrice = service?.UnitPrice ?? 0m;
                model.UserName = user?.FullName ?? string.Empty;
                model.PhoneNumber = user?.PhoneNumber ?? string.Empty;

                TempData["Error"] = "Please fill all required fields correctly.";
                return View(model);
            }

            var bookingId = _booking_repository.CreateBooking(userId.Value, model);

            if (bookingId > 0)
            {
                var otp = _booking_repository.CreateOtp(userId.Value);
                var user = _dashboard_repository.GetUserById(userId.Value);
                bool sent = false;
                if (!string.IsNullOrEmpty(user?.Email)) sent = _email_service.SendOtp(user.Email, otp);

                if (sent) TempData["Success"] = "Booking created. OTP sent to your email.";
                else { TempData["Success"] = "Booking created. OTP generated (delivery failed)."; TempData["OtpValue"] = otp; }

                return RedirectToAction("VerifyOtp", new { id = bookingId });
            }

            TempData["Error"] = "Booking failed. Please try again.";
            return View(model);
        }

        // BOOKINGS
        public IActionResult Bookings()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login", "Auth");

            var bookings = _booking_repository.GetUserBookings(userId.Value) ?? new List<UserBookingViewModel>();
            return View(bookings);
        }

        public IActionResult BookingDetails(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login", "Auth");

            var model = _booking_repository.GetBookingDetails(id, userId.Value);
            if (model == null) { TempData["Error"] = "Booking not found."; return RedirectToAction("Bookings"); }

            return View(model);
        }

        [HttpGet]
        public IActionResult CancelBooking(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login", "Auth");

            bool result = _booking_repository.CancelBooking(id, userId.Value);
            TempData[result ? "Success" : "Error"] = result ? "Booking cancelled." : "Cannot cancel booking.";
            return RedirectToAction("Bookings");
        }

        // PAYMENTS
        public IActionResult Payments()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login", "Auth");

            return View(_booking_repository.GetUserPayments(userId.Value));
        }

        public IActionResult PayNow(int id)
        {
            var model = _booking_repository.GetPaymentDetails(id);
            if (model == null) { TempData["Error"] = "Payment not found."; return RedirectToAction("Payments"); }
            return View(model);
        }

        [HttpPost]
        public IActionResult PayNow(int bookingId, string paymentMethod)
        {
            bool success = _booking_repository.CompletePayment(bookingId, paymentMethod);
            TempData[success ? "Success" : "Error"] = success ? "Payment successful." : "Payment failed.";
            return success ? RedirectToAction("BookingDetails", new { id = bookingId }) : RedirectToAction("Payments");
        }

        // OTP VERIFY (booking confirmation)
        [HttpGet]
        public IActionResult VerifyOtp(int id)
        {
            ViewBag.BookingId = id;
            ViewBag.VerifyAction = "VerifyOtp";
            return View();
        }

        [HttpPost]
        public IActionResult VerifyOtp(int bookingId, string otp)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login", "Auth");

            bool result = _booking_repository.VerifyOtp(userId.Value, otp);
            if (result) { TempData["Success"] = "OTP verified."; return RedirectToAction("BookingDetails", new { id = bookingId }); }
            TempData["Error"] = "Invalid or expired OTP.";
            return RedirectToAction("VerifyOtp", new { id = bookingId });
        }

        [HttpPost]
        public IActionResult ResendOtp(int bookingId)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (!userId.HasValue) return RedirectToAction("Login", "Auth");

            var user = _dashboard_repository.GetUserById(userId.Value);
            var otp = _booking_repository.CreateOtp(userId.Value);
            if (!string.IsNullOrEmpty(user?.Email)) _email_service.SendOtp(user.Email, otp);
            TempData["Success"] = "OTP resent.";
            return RedirectToAction("VerifyOtp", new { id = bookingId });
        }

        // Development lifecycle helpers (user-facing triggers)
        [HttpPost]
        public IActionResult SendToProviders(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId"); if (!userId.HasValue) return RedirectToAction("Login", "Auth");
            _booking_repository.SendToProviders(id);
            TempData["Success"] = "Booking sent to providers.";
            return RedirectToAction("BookingDetails", new { id });
        }

        [HttpPost]
        public IActionResult ProviderAccept(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId"); if (!userId.HasValue) return RedirectToAction("Login", "Auth");
            _booking_repository.ProviderAccepted(id, 1);
            TempData["Success"] = "Provider accepted the booking.";
            return RedirectToAction("BookingDetails", new { id });
        }

        [HttpPost]
        public IActionResult StartInProgress(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId"); if (!userId.HasValue) return RedirectToAction("Login", "Auth");
            _booking_repository.StartInProgress(id);
            TempData["Success"] = "Service started.";
            return RedirectToAction("BookingDetails", new { id });
        }

        [HttpPost]
        public IActionResult ProviderNear(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId"); if (!userId.HasValue) return RedirectToAction("Login", "Auth");
            _booking_repository.ProviderNearUser(id);
            TempData["Success"] = "Provider is near you.";
            return RedirectToAction("BookingDetails", new { id });
        }

        // Service completion OTP
        [HttpPost]
        public IActionResult SendCompletionOtp(int bookingId)
        {
            var userId = HttpContext.Session.GetInt32("UserId"); if (!userId.HasValue) return RedirectToAction("Login", "Auth");
            var booking = _booking_repository.GetBookingDetails(bookingId, userId.Value); if (booking == null) return RedirectToAction("Bookings");

            var otp = _booking_repository.CreateServiceCompletionOtp(bookingId);
            var user = _dashboard_repository.GetUserById(userId.Value);
            bool sent = false;
            if (!string.IsNullOrEmpty(user?.Email)) sent = _email_service.SendOtp(user.Email, otp);

            if (sent) TempData["Success"] = "Service completion OTP sent.";
            else { TempData["Success"] = "Service completion OTP generated (delivery failed)."; TempData["OtpValue"] = otp; }

            return RedirectToAction("VerifyCompletionOtp", new { id = bookingId });
        }

        [HttpGet]
        public IActionResult VerifyCompletionOtp(int id)
        {
            ViewBag.BookingId = id; ViewBag.VerifyAction = "VerifyCompletionOtpPost"; return View("VerifyOtp");
        }

        [HttpPost]
        public IActionResult VerifyCompletionOtpPost(int bookingId, string otp)
        {
            var userId = HttpContext.Session.GetInt32("UserId"); if (!userId.HasValue) return RedirectToAction("Login", "Auth");
            bool ok = _booking_repository.VerifyOtpForBooking(bookingId, userId.Value, otp);
            if (ok) { TempData["Success"] = "Service completed."; return RedirectToAction("PayNow", new { id = bookingId }); }
            TempData["Error"] = "Invalid service completion OTP."; return RedirectToAction("VerifyCompletionOtp", new { id = bookingId });
        }
    }
}
