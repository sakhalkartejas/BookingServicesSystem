using BookingService.DAL;
using BookingService.DAL.Interfaces;
using BookingService.Models;
using BookingService.Models.ViewModels;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Linq;


using System.IO;
using static Azure.Core.HttpHeader;
using Path = System.IO.Path;


namespace BookingService.UI.Controllers
{
    public class AdminController : Controller
    {
        private readonly IAdminRepository _adminRepo;

        private readonly AppDbContext _context;

        public AdminController(
            IAdminRepository adminRepo,
            AppDbContext context)
        {
            _adminRepo = adminRepo;

            _context = context;

           
        }

        // ================= DASHBOARD ================= //

        public IActionResult Dashboard()
        {
            var data = _adminRepo.GetDashboardData();

            ViewBag.NotificationCount =
                _adminRepo.GetUnreadNotificationCount();

            return View(data);
        }

        // Get notifications for admin (AJAX)
        [HttpGet]
        public IActionResult GetNotifications()
        {
            // Only return notifications related to admin items: complaints, fraud detection and contact messages
            var query = _context.Notifies
                .Where(n => n.NotificationText != null && (
                    n.NotificationText.ToLower().Contains("complaint") ||
                    n.NotificationText.ToLower().Contains("fraud") ||
                    n.NotificationText.ToLower().Contains("contact")
                ));

            var notifications = query
                .OrderByDescending(n => n.NotificationDate)
                .Take(20)
                .Select(n => new
                {
                    n.NotificationId,
                    n.NotificationText,
                    n.IsRead,
                    Date = n.NotificationDate.HasValue ? n.NotificationDate.Value.ToString("dd MMM yyyy hh:mm tt") : ""
                })
                .ToList();

            var unreadCount = query.Count(n => n.IsRead == false);

            return Json(new { success = true, notifications, unreadCount });
        }

        [HttpPost]
        public IActionResult MarkNotificationRead(int id)
        {
            var notif = _context.Notifies.FirstOrDefault(n => n.NotificationId == id);
            if (notif == null)
                return Json(new { success = false });

            try
            {
                // Remove the notification once read
                _context.Notifies.Remove(notif);
                _context.SaveChanges();

                return Json(new { success = true });
            }
            catch
            {
                return Json(new { success = false });
            }
        }

        // ================= USERS ================= //

        public IActionResult Users()
        {
            var users = _adminRepo.GetAllUsers();

            ViewBag.NotificationCount =
                _adminRepo.GetUnreadNotificationCount();

            return View(users);
        }

        public IActionResult BlockUser(int id)
        {
            var user =
                _context.AppUsers
                .FirstOrDefault(x => x.UserId == id);

            if (user == null)
                return NotFound();

            user.Status = "Blocked";

            user.IsBlocked = true;

            _context.SaveChanges();

            TempData["success"] =
                "User Blocked Successfully";

            return RedirectToAction("Users");
        }

        public IActionResult UnblockUser(int id)
        {
            var user =
                _context.AppUsers
                .FirstOrDefault(x => x.UserId == id);

            if (user == null)
                return NotFound();

            user.Status = "Active";

            user.IsBlocked = false;

            _context.SaveChanges();

            TempData["success"] =
                "User Unblocked Successfully";

            return RedirectToAction("Users");
        }

        public IActionResult UserDetails(int id)
        {
            var user =
                _adminRepo.GetAllUsers()
                .FirstOrDefault(x => x.UserId == id);

            if (user == null)
                return NotFound();

            return View(user);
        }

        // ================= PROVIDERS ================= //

        public IActionResult Providers()
        {
            var providers =
                _adminRepo.GetAllProviders();

            ViewBag.NotificationCount =
                _adminRepo.GetUnreadNotificationCount();

            return View(
                "~/Views/Admin/Providers.cshtml",
                providers);
        }

        public IActionResult ProviderLocation(int id)
        {
            var data =
                (from p in _context.ProviderProfiles
                 join u in _context.AppUsers
                 on p.UserId equals u.UserId
                 where p.ProviderId == id
                 select new
                 {
                     Provider = p,
                     User = u
                 }).FirstOrDefault();

            if (data == null)
                return NotFound();




            // Try to read Address from User entity if present (some schemas store address separately)
            string address = string.Empty;
            try
            {
                var userType = data.User?.GetType();
                if (userType != null)
                {
                    var addrProp = userType.GetProperty("Address");
                    if (addrProp != null)
                    {
                        address = addrProp.GetValue(data.User)?.ToString() ?? string.Empty;
                    }
                }
            }
            catch
            {
                // ignore reflection errors
            }

            if (string.IsNullOrWhiteSpace(address))
            {
                address = data.User?.City ?? string.Empty;
            }

            var model = new ProviderLocationViewModel
            {
                ProviderId = data.Provider?.ProviderId ?? 0,
                FullName = data.User?.FullName ?? string.Empty,
                ProfileImage = data.User?.ProfileImage,
                IsAvailable = data.Provider?.IsAvailable ?? false,

                Address = address,
                CurrentLatitude = data.Provider?.CurrentLatitude,
                CurrentLongitude = data.Provider?.CurrentLongitude,

                LastUpdated = DateTime.Now
            };

            return View(model);
        }

        // ================= CONTACT MESSAGES =================
        public IActionResult ContactMessages()
        {
            var messages = _context.ContactMessages
                .OrderByDescending(c => c.CreatedDate)
                .Select(c => new
                {
                    c.ContactId,
                    FullName = c.FullName ?? "",
                    Email = c.Email ?? "",
                    Subject = c.Subject ?? "",
                    Message = c.Message ?? "",
                    CreatedDate = c.CreatedDate
                })
                .ToList();

            ViewBag.NotificationCount = _adminRepo.GetUnreadNotificationCount();

            return View(messages);
        }

        public IActionResult ProviderAttendance(int id)
        {
            var data =
                (from p in _context.ProviderProfiles
                 join u in _context.AppUsers
                 on p.UserId equals u.UserId
                 where p.ProviderId == id
                 select new
                 {
                     Provider = p,
                     User = u
                 }).FirstOrDefault();

            if (data == null)
                return NotFound();

            var attendanceRecords = _context.ProviderAttendances
                .Where(x => x.ProviderId == id)
                .ToList();

            int presentDays = attendanceRecords.Count(x => x.Status == "Present");
            int absentDays = attendanceRecords.Count(x => x.Status == "Absent");
            int totalDays = attendanceRecords.Count;

            int attendancePercentage =
                totalDays > 0 ? (presentDays * 100) / totalDays : 0;

            var lastActive = attendanceRecords
                .OrderByDescending(x => x.CheckInTime)
                .Select(x => x.CheckInTime)
                .FirstOrDefault();

            var model = new ProviderAttendanceViewModel
            {
                ProviderId = data.Provider.ProviderId,

                FullName = data.User.FullName ?? "",
                Email = data.User.Email ?? "",
                PhoneNumber = data.User.PhoneNumber ?? "",
                ProfileImage = data.User.ProfileImage,

                Rating = data.Provider.Rating,
                IsAvailable = data.Provider.IsAvailable ?? false,

                TotalBookings =
                    _context.Bookings.Count(x => x.ProviderId == id),

                PresentDays = presentDays,
                AbsentDays = absentDays,
                AttendancePercentage = attendancePercentage,

                LastActiveTime = lastActive
            };

            // Ensure Rating is populated: if profile rating is null or zero, compute average from reviews
            try
            {
                if (model.Rating == null || model.Rating == 0)
                {
                    var ratings = _context.Reviews
                        .Where(r => r.ProviderId == id)
                        .Select(r => (decimal?)r.Rating)
                        .ToList();

                    if (ratings != null && ratings.Any())
                    {
                        model.Rating = ratings.Average();
                    }
                    else
                    {
                        model.Rating = model.Rating ?? 0m;
                    }
                }
            }
            catch
            {
                // ignore aggregation errors
            }

            return View(model);
        }

        public IActionResult BlockProvider(int id)
        {
            var provider =
                _context.ProviderProfiles
                .FirstOrDefault(x => x.ProviderId == id);

            if (provider == null)
                return NotFound();

            var user =
                _context.AppUsers
                .FirstOrDefault(x => x.UserId == provider.UserId);

            if (user != null)
            {
                user.Status = "Blocked";

                user.IsBlocked = true;

                _context.SaveChanges();
            }

            TempData["success"] =
                "Provider Blocked Successfully";

            return RedirectToAction("Providers");
        }

        public IActionResult UnblockProvider(int id)
        {
            var provider =
                _context.ProviderProfiles
                .FirstOrDefault(x => x.ProviderId == id);

            if (provider == null)
                return NotFound();

            var user =
                _context.AppUsers
                .FirstOrDefault(x => x.UserId == provider.UserId);

            if (user != null)
            {
                user.Status = "Active";

                user.IsBlocked = false;

                _context.SaveChanges();
            }

            TempData["success"] =
                "Provider Unblocked Successfully";

            return RedirectToAction("Providers");
        }

        public IActionResult ProviderDetails(int id)
        {
            var data =
                (from p in _context.ProviderProfiles
                 join u in _context.AppUsers
                 on p.UserId equals u.UserId
                 where p.ProviderId == id
                 select new ProviderViewModel
                 {
                     ProviderId = p.ProviderId,

                     UserId = u.UserId,

                     FullName = u.FullName ?? "",

                     Email = u.Email ?? "",

                     PhoneNumber = u.PhoneNumber ?? "",

                     ProfileImage = u.ProfileImage,

                     ExperienceYears =
                        p.ExperienceYears ?? 0,

                     Skills = p.Skills,

                     Rating = p.Rating,

                     IsAvailable =
                        p.IsAvailable ?? false,

                     Status = u.Status ?? ""

                 }).FirstOrDefault();

            if (data == null)
                return NotFound();

            // Load provider categories and services
            var provider = _context.ProviderProfiles.FirstOrDefault(x => x.ProviderId == id);

            if (provider != null)
            {
                var providerServiceEntries = _context.ProviderServices
                    .Where(ps => ps.ProviderId == provider.ProviderId)
                    .Include(ps => ps.Service!)
                        .ThenInclude(s => s.Category)
                    .ToList();

                if (providerServiceEntries != null && providerServiceEntries.Any())
                {
                    // Categories: distinct
                    var categories = providerServiceEntries
                        .Where(ps => ps.Service != null && ps.Service.Category != null)
                        .Select(ps =>
                        {
                            var svc = ps.Service!;
                            var cat = svc.Category!;
                            return new CategoryViewModel
                            {
                                CategoryId = cat.CategoryId,
                                CategoryName = cat.CategoryName ?? string.Empty,
                                CategoryImage = cat.CategoryImage,
                                IsActive = cat.IsActive ?? false
                            };
                        })
                        .DistinctBy(c => c.CategoryId)
                        .ToList();

                    // Services
                    var services = providerServiceEntries
                        .Where(ps => ps.Service != null)
                        .Select(ps => new ServiceViewModel
                        {
                            ServiceId = ps.ServiceId,
                            ServiceName = ps.Service != null ? ps.Service.ServiceName ?? string.Empty : string.Empty,
                            CategoryId = ps.Service != null ? ps.Service.CategoryId : null,
                            IsActive = ps.IsActive
                        })
                        .ToList();

                    data.Categories = categories;
                    data.Services = services;
                }
            }

            // Ensure Rating is populated: if profile rating is null or zero, compute average from reviews
            try
            {
                if (data.Rating == null || data.Rating == 0)
                {
                    var ratings = _context.Reviews
                        .Where(r => r.ProviderId == id)
                        .Select(r => (decimal?)r.Rating)
                        .ToList();

                    if (ratings != null && ratings.Any())
                    {
                        data.Rating = ratings.Average();
                    }
                    else
                    {
                        data.Rating = data.Rating ?? 0m;
                    }
                }
            }
            catch
            {
                // ignore aggregation errors
            }

            return View(data);
        }

        // ================= CATEGORIES ================= //

        public IActionResult Categories()
        {
            var categories = _context.Categories
                .Select(c => new CategoryViewModel
                {
                    CategoryId = c.CategoryId,
                    CategoryName = c.CategoryName,
                    CategoryImage = c.CategoryImage,
                    IsActive = c.IsActive ?? false
                }).ToList();

            return View(categories);
        }

        [HttpGet]
        public IActionResult CreateCategory()
        {
            return View();
        }

        [HttpPost]
        public IActionResult CreateCategory(CategoryViewModel model, IFormFile? ImageFile)
        {
            string? fileName = null;

            if (ImageFile != null)
            {
                string uploadFolder =
                    Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "wwwroot/CategoryImages");

                // Create directory if it doesn't exist
                if (!Directory.Exists(uploadFolder))
                    Directory.CreateDirectory(uploadFolder);

                fileName =
                    Guid.NewGuid().ToString() +
                    Path.GetExtension(ImageFile.FileName);

                string filePath =
                    Path.Combine(uploadFolder, fileName);

                using (var stream =
                    new FileStream(filePath, FileMode.Create))
                {
                    ImageFile.CopyTo(stream);
                }
            }

            var name = (model.CategoryName ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Category name is required.";
                return View(model);
            }

            // check duplicate (case-insensitive)
            var exists = _context.Categories.Any(c => c.CategoryName != null && c.CategoryName.ToLower() == name.ToLower());

            if (exists)
            {
                TempData["Error"] = "Category already present";
                return View(model);
            }

            Category category = new Category()
            {
                CategoryName = name,

                CategoryImage = fileName,

                IsActive = model.IsActive
            };

            _adminRepo.AddCategory(category);

            TempData["success"] = "Category created successfully";

            return RedirectToAction("Categories");
        }

        [HttpGet]
        public IActionResult EditCategory(int id)
        {
            var category = _context.Categories.FirstOrDefault(x => x.CategoryId == id);

            if (category == null)
                return NotFound();

            var model = new CategoryViewModel
            {
                CategoryId = category.CategoryId,
                CategoryName = category.CategoryName,
                CategoryImage = category.CategoryImage,
                IsActive = category.IsActive ?? false
            };

            return View(model);
        }

        [HttpPost]
        public IActionResult EditCategory(CategoryViewModel model, IFormFile? ImageFile)
        {
            var category = _context.Categories.FirstOrDefault(x => x.CategoryId == model.CategoryId);

            if (category == null)
                return NotFound();

            category.CategoryName = model.CategoryName ?? "";
            category.IsActive = model.IsActive;

            if (ImageFile != null)
            {
                string uploadFolder =
                    Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "wwwroot/CategoryImages");

                // Create directory if it doesn't exist
                if (!Directory.Exists(uploadFolder))
                    Directory.CreateDirectory(uploadFolder);

                string fileName =
                    Guid.NewGuid().ToString() +
                    Path.GetExtension(ImageFile.FileName);

                string filePath =
                    Path.Combine(uploadFolder, fileName);

                using (var stream =
                    new FileStream(filePath, FileMode.Create))
                {
                    ImageFile.CopyTo(stream);
                }

                category.CategoryImage = fileName;
            }

            try
            {
                _context.SaveChanges();
                TempData["success"] = "Category updated successfully";
            }
            catch (Exception ex)
            {
                TempData["error"] = $"Error updating category: {ex.Message}";
            }

            return RedirectToAction("Categories");
        }

        public IActionResult DeleteCategory(int id)
        {
            try
            {
                var category = _context.Categories.FirstOrDefault(x => x.CategoryId == id);

                if (category == null)
                    return NotFound();

                _context.Categories.Remove(category);
                _context.SaveChanges();

                TempData["success"] = "Category deleted successfully";
            }
            catch (Exception ex)
            {
                TempData["error"] = $"Error deleting category: {ex.Message}";
            }

            return RedirectToAction("Categories");
        }


        // ================= SERVICES ================= //

        public IActionResult Services()
        {
            var services = _context.Services
                .Join(_context.Categories, s => s.CategoryId, c => c.CategoryId,
                    (s, c) => new ServiceViewModel
                    {
                        ServiceId = s.ServiceId,
                        ServiceName = s.ServiceName,
                        ServiceImage = s.ServiceImage,
                        CategoryId = s.CategoryId,
                        CategoryName = c.CategoryName,
                        Price = s.Price,
                        IsActive = s.IsActive ?? false,
                        Description = s.Description
                    }).ToList();

            return View(services);
        }
        [HttpGet]
        public IActionResult CreateService()
        {
            ViewBag.Categories =
                new SelectList(
                    _context.Categories,
                    "CategoryId",
                    "CategoryName");

            return View();
        }

        [HttpPost]
        public IActionResult CreateService(ServiceViewModel model, IFormFile? ImageFile)
        {
            string? fileName = null;

            if (ImageFile != null)
            {
                string uploadFolder =
                    Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "wwwroot/ServiceImages");

                // Create directory if it doesn't exist
                if (!Directory.Exists(uploadFolder))
                    Directory.CreateDirectory(uploadFolder);

                fileName =
                    Guid.NewGuid().ToString() +
                    Path.GetExtension(ImageFile.FileName);

                string filePath =
                    Path.Combine(uploadFolder, fileName);

                using (var stream =
                    new FileStream(filePath, FileMode.Create))
                {
                    ImageFile.CopyTo(stream);
                }
            }

            var name = (model.ServiceName ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(name) || model.CategoryId == 0)
            {
                TempData["Error"] = "Service name and category are required.";
                ViewBag.Categories = new SelectList(_context.Categories, "CategoryId", "CategoryName");
                return View(model);
            }

            // check duplicate service in same category (case-insensitive)
            var exists = _context.Services.Any(s => s.ServiceName != null && s.ServiceName.ToLower() == name.ToLower() && s.CategoryId == model.CategoryId);

            if (exists)
            {
                TempData["Error"] = "Service is already present";
                ViewBag.Categories = new SelectList(_context.Categories, "CategoryId", "CategoryName");
                return View(model);
            }

            Service service = new Service()
            {
                CategoryId = model.CategoryId,

                ServiceName = name,

                Description =
                    model.Description ?? string.Empty,

                Price = model.Price,

                ServiceImage = fileName,

                IsActive = model.IsActive
            };

            _adminRepo.AddService(service);

            TempData["success"] = "Service created successfully";

            return RedirectToAction("Services");
        }

        [HttpGet]
        public IActionResult EditService(int id)
        {
            var service = _context.Services.FirstOrDefault(x => x.ServiceId == id);

            if (service == null)
                return NotFound();

            ViewBag.Categories =
                new SelectList(
                    _context.Categories,
                    "CategoryId",
                    "CategoryName");

            var model = new ServiceViewModel
            {
                ServiceId = service.ServiceId,
                ServiceName = service.ServiceName,
                ServiceImage = service.ServiceImage,
                CategoryId = service.CategoryId,
                Price = service.Price,
                IsActive = service.IsActive ?? false,
                Description = service.Description
            };

            return View(model);
        }

        [HttpPost]
        public IActionResult EditService(ServiceViewModel model, IFormFile? ImageFile)
        {
            var service = _context.Services.FirstOrDefault(x => x.ServiceId == model.ServiceId);

            if (service == null)
                return NotFound();

            service.ServiceName = model.ServiceName ?? "";
            service.Description = model.Description ?? "";
            service.CategoryId = model.CategoryId;
            service.Price = model.Price;
            service.IsActive = model.IsActive;

            if (ImageFile != null)
            {
                string uploadFolder =
                    Path.Combine(
                        Directory.GetCurrentDirectory(),
                        "wwwroot/ServiceImages");

                // Create directory if it doesn't exist
                if (!Directory.Exists(uploadFolder))
                    Directory.CreateDirectory(uploadFolder);

                string fileName =
                    Guid.NewGuid().ToString() +
                    Path.GetExtension(ImageFile.FileName);

                string filePath =
                    Path.Combine(uploadFolder, fileName);

                using (var stream =
                    new FileStream(filePath, FileMode.Create))
                {
                    ImageFile.CopyTo(stream);
                }

                service.ServiceImage = fileName;
            }

            try
            {
                _context.SaveChanges();
                TempData["success"] = "Service updated successfully";
            }
            catch (Exception ex)
            {
                TempData["error"] = $"Error updating service: {ex.Message}";
            }

            return RedirectToAction("Services");
        }

        public IActionResult DeleteService(int id)
        {
            try
            {
                var service = _context.Services.FirstOrDefault(x => x.ServiceId == id);

                if (service == null)
                    return NotFound();

                _context.Services.Remove(service);
                _context.SaveChanges();

                TempData["success"] = "Service deleted successfully";
            }
            catch (Exception ex)
            {
                TempData["error"] = $"Error deleting service: {ex.Message}";
            }

            return RedirectToAction("Services");
        }

        // ================= BOOKINGS ================= //

        public IActionResult Bookings()
        {
            var bookings =
                _adminRepo.GetAllBookings();

            ViewBag.NotificationCount =
                _adminRepo.GetUnreadNotificationCount();

            return View(bookings);
        }

        public IActionResult BookingDetails(int id)
        {
            var booking =
                _adminRepo.GetBookingById(id);

            if (booking == null)
                return NotFound();

            return View(booking);
        }

        public IActionResult CancelBooking(int id)
        {
            _adminRepo.CancelBooking(id);

            TempData["success"] =
                "Booking cancelled successfully";

            return RedirectToAction("Bookings");
        }

        // ================= BOOKING PDF ================= //

        public IActionResult GenerateInvoice(int id)
        {
            var booking = _adminRepo.GetBookingById(id);

            if (booking == null)
                return NotFound();

            MemoryStream stream = new MemoryStream();

            try
            {
                PdfWriter writer = new PdfWriter(stream);
                PdfDocument pdf = new PdfDocument(writer);
                Document document = new Document(pdf);

                // =====================
                // TITLE
                // =====================
                Paragraph title = new Paragraph("BOOKING INVOICE")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFontSize(20);

                document.Add(title);
                document.Add(new Paragraph("\n"));

                // =====================
                // TABLE
                // =====================
                Table table = new Table(2)
                    .SetWidth(UnitValue.CreatePercentValue(100));

                void AddRow(string key, string value)
                {
                    table.AddCell(new Cell()
                        .Add(new Paragraph(key).SetFontSize(12)));

                    table.AddCell(new Cell()
                        .Add(new Paragraph(value ?? "-")));
                }

                AddRow("Booking ID", booking.BookingId.ToString());
                AddRow("User", booking.UserName ?? "-");
                AddRow("Provider", booking.ProviderName ?? "-");
                AddRow("Service", booking.ServiceName ?? "-");
                AddRow("Date", booking.ServiceDate?.ToString("dd MMM yyyy") ?? "-");
                AddRow("Amount", $"₹{booking.TotalAmount}");
                AddRow("Status", booking.BookingStatus ?? "-");

                document.Add(table);

                // =====================
                // FOOTER
                // =====================
                document.Add(new Paragraph("\n"));
                document.Add(new Paragraph("Thank you for your booking!")
                    .SetFontSize(14)
                    .SetTextAlignment(TextAlignment.CENTER));

                document.Close();
                pdf.Close();
                writer.Close();

                byte[] fileBytes = stream.ToArray();
                stream.Dispose();

                return File(fileBytes, "application/pdf", $"Invoice_{booking.BookingId}.pdf");
            }
            catch
            {
                stream.Dispose();
                throw;
            }
        }
        // ================= PAYMENTS ================= //

        public IActionResult Payments()
        {
            var payments =
                _adminRepo.GetAllPayments();

            ViewBag.NotificationCount =
                _adminRepo.GetUnreadNotificationCount();

            return View(payments);
        }

        // ================= PAYMENT PDF ================= //

        public IActionResult GeneratePaymentInvoice(int id)
        {
            var payment = _context.Payments
                .Where(x => x.PaymentId == id)
                .Select(x => new PaymentViewModel
                {
                    PaymentId = x.PaymentId,
                    BookingId = x.BookingId ?? 0,
                    Amount = x.Amount,
                    PaymentMethod = x.PaymentMethod,
                    PaymentStatus = x.PaymentStatus,
                    TransactionId = x.TransactionId,
                    PaymentDate = x.PaymentDate
                })
                .FirstOrDefault();

            if (payment == null)
                return NotFound();

            MemoryStream stream = new MemoryStream();

            try
            {
                PdfWriter writer = new PdfWriter(stream);
                PdfDocument pdf = new PdfDocument(writer);
                Document document = new Document(pdf);

                // =====================
                // TITLE
                // =====================
                Paragraph title = new Paragraph("PAYMENT INVOICE")
                    .SetTextAlignment(TextAlignment.CENTER)
                    .SetFontSize(20);

                document.Add(title);
                document.Add(new Paragraph("\n"));

                // =====================
                // TABLE
                // =====================
                Table table = new Table(2)
                    .SetWidth(UnitValue.CreatePercentValue(100));

                void AddRow(string key, string value)
                {
                    table.AddCell(new Cell()
                        .Add(new Paragraph(key).SetFontSize(12)));

                    table.AddCell(new Cell()
                        .Add(new Paragraph(value ?? "-")));
                }

                AddRow("Payment ID", "#" + payment.PaymentId);
                AddRow("Booking ID", "#" + payment.BookingId);
                AddRow("Amount", "₹" + payment.Amount);
                AddRow("Payment Method", payment.PaymentMethod ?? "-");
                AddRow("Transaction ID", payment.TransactionId ?? "-");
                AddRow("Payment Date", payment.PaymentDate?.ToString("dd MMM yyyy") ?? "-");
                AddRow("Status", payment.PaymentStatus ?? "-");

                document.Add(table);

                // =====================
                // FOOTER
                // =====================
                document.Add(new Paragraph("\n"));
                document.Add(new Paragraph("Thank you for your payment!")
                    .SetFontSize(14)
                    .SetTextAlignment(TextAlignment.CENTER));

                document.Close();
                pdf.Close();
                writer.Close();

                byte[] fileBytes = stream.ToArray();
                stream.Dispose();

                return File(fileBytes, "application/pdf", $"PaymentInvoice_{payment.PaymentId}.pdf");
            }
            catch
            {
                stream.Dispose();
                throw;
            }
        }
        // ================= REFUND ================= //

        [HttpPost]
        public JsonResult Refund(int id)
        {
            try
            {
                var payment =
                    _context.Payments
                    .FirstOrDefault(x => x.PaymentId == id);

                if (payment == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Payment not found"
                    });
                }

                if (payment.PaymentStatus == "Refunded")
                {
                    return Json(new
                    {
                        success = false,
                        message = "Already refunded"
                    });
                }

                payment.PaymentStatus = "Refunded";

                _context.SaveChanges();

                return Json(new
                {
                    success = true,
                    message = "Refund successful"
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        // ================= review ================= //
        public IActionResult Reviews()
        {
            var reviews = _context.Reviews
                .Select(r => new ReviewViewModel
                {
                    ReviewId = r.ReviewId,
                    UserName = r.User != null ? r.User.FullName : "",
                    ProviderName = r.Provider != null && r.Provider.User != null
            ? r.Provider.User.FullName
            : "",
                    Rating = r.Rating,
                    ReviewText = r.ReviewText,
                    ReviewDate = r.ReviewDate
                }).ToList();

            return View(reviews);
        }

        [HttpPost]
        public IActionResult DeleteReview(int id)
        {
            var review = _context.Reviews.FirstOrDefault(x => x.ReviewId == id);

            if (review == null)
                return Json(new { success = false });

            _context.Reviews.Remove(review);
            _context.SaveChanges();

            return Json(new { success = true });
        }

        [HttpPost]
        public JsonResult FraudCheck(int id)
        {
            try
            {
                var review = _context.Reviews.FirstOrDefault(x => x.ReviewId == id);

                if (review == null)
                    return Json(new { success = false, message = "Review not found" });

                // Create a fraud detection record instead of marking the review itself
                var existingFraud = _context.FraudDetections
                    .FirstOrDefault(x => x.UserId == review.UserId && (x.FraudReason != null && x.FraudReason.Contains("Review")));

                if (existingFraud != null)
                {
                    // Toggle by removing if exists
                    _context.FraudDetections.Remove(existingFraud);
                    _context.SaveChanges();

                    return Json(new
                    {
                        success = true,
                        message = "Fraud flag has been removed from this review.",
                        isFraud = false
                    });
                }
                else
                {
                    // Create new fraud detection
                    var fraudDetection = new FraudDetection
                    {
                        UserId = review.UserId ?? 0,
                        FraudReason = $"Fraudulent Review (ID: {review.ReviewId})",
                        FraudScore = 75,
                        IsBlocked = false,
                        CreatedDate = DateTime.Now
                    };

                    _context.FraudDetections.Add(fraudDetection);
                    _context.SaveChanges();

                    return Json(new
                    {
                        success = true,
                        message = "Review has been flagged as potentially fraudulent and will be reviewed by moderators.",
                        isFraud = true
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ================= Complaints ================= //
        public IActionResult Complaints() 
        { 
            var complaints = _adminRepo.GetAllComplaints(); 
            ViewBag.NotificationCount = _adminRepo.GetUnreadNotificationCount(); 
            return View(complaints); 
        }

        [HttpPost]
        public JsonResult UpdateStatus(int id, string status)
        {
            try
            {
                var fraud = _context.FraudDetections
                    .FirstOrDefault(x => x.FraudId == id);

                if (fraud == null)
                    return Json(new { success = false, message = "Not found" });

                if (status == "Blocked")
                    fraud.IsBlocked = true;

                else if (status == "Resolved")
                    fraud.IsBlocked = false;

                _context.SaveChanges();

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        [HttpPost]
        public IActionResult ResolveComplaint(int id)
        {
            var complaint = _context.Complaints.FirstOrDefault(c => c.ComplaintId == id);

            if (complaint == null)
            {
                return NotFound();
            }

            complaint.ComplaintStatus = "Resolved";  

            _context.SaveChanges();

            return Json(new { success = true });
        }

        [HttpPost]
        public JsonResult UpdateComplaintStatus(int id, string status)
        {
            try
            {
                var complaint = _context.Complaints
                    .FirstOrDefault(x => x.ComplaintId == id);

                if (complaint == null)
                    return Json(new { success = false, message = "Complaint not found" });

                complaint.ComplaintStatus = status;

                _context.SaveChanges();

                return Json(new { success = true, message = $"Complaint marked as {status}" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ================= Coupons ================= //

        public IActionResult Coupons()
        {
            // ensure expired coupons are marked
            ExpireCoupons();

            // show only non-expired coupons (Active or Inactive). Expired coupons are shown in ExpiredCoupons view.
            var today = DateTime.Now.Date;

            var data = _context.CouponMasters
                .Where(c => c.ExpiryDate == null || c.ExpiryDate.Value.Date >= today)
                .Select(c => new CouponViewModel
                {
                    CouponId = c.CouponId,
                    CouponCode = c.CouponCode,
                    DiscountPercent = c.DiscountPercent,
                    ExpiryDate = c.ExpiryDate,
                    IsActive = c.IsActive
                })
                .ToList();

            ViewBag.NotificationCount = _adminRepo.GetUnreadNotificationCount();

            return View(data);
        }

        // =========================
        // CREATE COUPON (GET)
        // =========================
        [HttpGet]
        public IActionResult CreateCoupon()
        {
            return View();
        }

        // =========================
        // ADD COUPON
        // =========================
        [HttpPost]
        public IActionResult AddCoupon(CouponViewModel model)
        {
            if (model == null)
                return Json(new { success = false, message = "Invalid data" });

            var coupon = new CouponMaster
            {
                CouponCode = model.CouponCode,
                DiscountPercent = model.DiscountPercent,
                ExpiryDate = model.ExpiryDate,
                IsActive = model.IsActive ?? true
            };

            _context.CouponMasters.Add(coupon);
            _context.SaveChanges();

            return Json(new { success = true });
        }

         // =========================
        // EDIT (GET)
        // =========================
        [HttpGet]
        public IActionResult EditCoupon(int id)
        {
            var data = _context.CouponMasters.FirstOrDefault(x => x.CouponId == id);

            if (data == null)
                return NotFound();

            var model = new CouponViewModel
            {
                CouponId = data.CouponId,
                CouponCode = data.CouponCode,
                DiscountPercent = data.DiscountPercent,
                ExpiryDate = data.ExpiryDate,
                IsActive = data.IsActive
            };

            return View(model);
        }

        // =========================
        // EDIT (POST)
        // =========================
        [HttpPost]
        public IActionResult EditCoupon(CouponViewModel model)
        {
            var coupon = _context.CouponMasters.FirstOrDefault(x => x.CouponId == model.CouponId);

            if (coupon == null)
                return Json(new { success = false, message = "Coupon not found" });

            coupon.CouponCode = model.CouponCode;
            coupon.DiscountPercent = model.DiscountPercent;
            coupon.ExpiryDate = model.ExpiryDate;
            coupon.IsActive = model.IsActive;

            _context.SaveChanges();

            return Json(new { success = true });
        }

        // =========================
        // DELETE COUPON
        // =========================
        [HttpPost]
        public IActionResult DeleteCoupon(int id)
        {
            var coupon = _context.CouponMasters.FirstOrDefault(x => x.CouponId == id);

            if (coupon == null)
                return Json(new { success = false, message = "Not found" });

            _context.CouponMasters.Remove(coupon);
            _context.SaveChanges();

            return Json(new { success = true });
        }

        // =========================
        // AUTO EXPIRE COUPONS
        // =========================
        private void ExpireCoupons()
        {
            var today = DateTime.Now;

            var expiredCoupons = _context.CouponMasters
                .Where(c => c.ExpiryDate < today && c.IsActive == true)
                .ToList();

            if (expiredCoupons.Any())
            {
                foreach (var c in expiredCoupons)
                {
                    c.IsActive = false;
                }

                _context.SaveChanges();
            }
        }

        public IActionResult ExpiredCoupons()
        {
            var today = DateTime.Now.Date;

            var data = _context.CouponMasters
                .Where(c => c.ExpiryDate.HasValue && c.ExpiryDate.Value.Date < today)
                .Select(c => new CouponViewModel
                {
                    CouponId = c.CouponId,
                    CouponCode = c.CouponCode,
                    DiscountPercent = c.DiscountPercent,
                    ExpiryDate = c.ExpiryDate,
                    IsActive = c.IsActive
                })
                .ToList();

            ViewBag.NotificationCount = _adminRepo.GetUnreadNotificationCount();

            return View(data);
        }

        // ================= frauds ================= //
        public IActionResult FraudDetection()
        {
            var frauds = GetAllFrauds();
            ViewBag.NotificationCount = _adminRepo.GetUnreadNotificationCount();
            return View(frauds);
        }

        public List<FraudViewModel> GetAllFrauds()
        {
            return (from fraud in _context.FraudDetections

                    join user in _context.AppUsers
                    on fraud.UserId equals user.UserId

                    select new FraudViewModel
                    {
                        FraudId = fraud.FraudId,

                        UserName = user.FullName ?? string.Empty,

                        FraudType = fraud.FraudReason,

                        RiskLevel = fraud.FraudScore.HasValue
                            ? fraud.FraudScore.Value.ToString()
                            : null,

                        Description = fraud.FraudReason,

                        // FIXED STATUS
                        Status = fraud.IsBlocked == true
                            ? "Blocked"
                            : "Resolved",

                        DetectedDate = fraud.CreatedDate

                    }).ToList();
        }

        // ================= Reports ================= //
        public IActionResult Reports()
        {
            var model = new ReportViewModel
            {
                TotalBookings = _context.Bookings.Count(),

                TotalUsers = _context.AppUsers.Count(),

                TotalProviders = _context.ProviderProfiles.Count(),

                TotalRevenue = _context.Payments
                .Where(x => x.PaymentStatus == "Paid")
                   .Sum(x => x.Amount ?? 0),

                PendingComplaints = _context.Complaints
                    .Count(x => x.ComplaintStatus == "Pending"),

                FraudAlerts = _context.FraudDetections
                    .Count(x => x.IsBlocked == true),

                Months = new List<string>
        {
            "Jan", "Feb", "Mar", "Apr", "May", "Jun"
        },

                RevenueData = new List<decimal>
        {
            12000, 18000, 25000, 30000, 38000, 50000
        },

                BookingData = new List<int>
        {
            20, 35, 50, 70, 95, 120
        }
            };

            return View(model);
        }
    }


}