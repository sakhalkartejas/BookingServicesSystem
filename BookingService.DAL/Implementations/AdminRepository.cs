using BookingService.DAL.Interfaces;
using BookingService.Models;
using BookingService.Models.ViewModels;
using Microsoft.EntityFrameworkCore;


namespace BookingService.DAL.Implementations
{
    public class AdminRepository : IAdminRepository
    {
        private readonly AppDbContext _context;

        public AdminRepository(AppDbContext context)
        {
            _context = context;
        }

        // =========================
        // DASHBOARD
        // =========================

        public AdminDashboardViewModel GetDashboardData()
        {
            return new AdminDashboardViewModel
            {
                TotalUsers =
                    _context.AppUsers.Count(x => x.Role == "User"),

                TotalProviders =
                    _context.AppUsers.Count(x => x.Role == "Provider"),

                TotalBookings =
                    _context.Bookings.Count(),

                TotalRevenue =
                    _context.Payments
                        .Where(x => x.PaymentStatus == "Paid")
                        .Sum(x => (decimal?)x.Amount) ?? 0,

                TotalComplaints =
                    _context.Complaints.Count(),

                // IF Complaint model has no Status field
                PendingComplaints =
                    _context.Complaints.Count(),

                FraudAlerts =
                    _context.FraudDetections.Count(),

                RecentBookings =
                    _context.Bookings
                        .OrderByDescending(x => x.BookingId)
                        .Take(5)
                        .Select(x => new BookingViewModel
                        {
                            BookingId = x.BookingId,

                            UserName = x.User != null ? x.User.FullName : "",

                            ServiceName = x.Service != null ? x.Service.ServiceName : "",

                            BookingStatus = x.BookingStatus ?? string.Empty
                        }).ToList()
            };
        }

        // =========================
        // USERS
        // =========================

        public List<UserViewModel> GetAllUsers()
        {
            return _context.AppUsers
                .Where(x => x.Role == "User")
                .Select(x => new UserViewModel
                {
                    UserId = x.UserId,
                    FullName = x.FullName ?? string.Empty,
                    Email = x.Email ?? string.Empty,
                    PhoneNumber = x.PhoneNumber ?? string.Empty,
                    City = x.City ?? string.Empty,
                    Address = x.Address ?? string.Empty,
                    ProfileImage = x.ProfileImage,
                    Role = x.Role ?? string.Empty,
                    Status = x.Status ?? string.Empty
                })
                .ToList();
        }

        public AppUser? GetUserById(int id)
        {
            return _context.AppUsers.FirstOrDefault(x => x.UserId == id);
        }

        public void UpdateUser(AppUser user)
        {
            _context.AppUsers.Update(user);
            _context.SaveChanges();
        }

        // =========================
        // PROVIDERS
        // =========================

        public List<ProviderViewModel> GetAllProviders()
        {
            var list = (from user in _context.AppUsers
                    join provider in _context.ProviderProfiles
                    on user.UserId equals provider.UserId
                    where user.Role == "Provider"
                    select new ProviderViewModel
                    {
                        ProviderId = provider.ProviderId,
                        UserId = user.UserId,
                        FullName = user.FullName ?? string.Empty,
                        Email = user.Email ?? string.Empty,
                        PhoneNumber = user.PhoneNumber ?? string.Empty,
                        ProfileImage = user.ProfileImage,
                        ExperienceYears = provider.ExperienceYears ?? 0,
                        Skills = provider.Skills,
                        Rating = provider.Rating,
                        IsAvailable = provider.IsAvailable ?? false,
                        Status = user.Status ?? string.Empty
                    }).ToList();

            // Populate categories and services for each provider
            foreach (var item in list)
            {
                var providerServices = _context.ProviderServices
                    .Where(ps => ps.ProviderId == item.ProviderId)
                    .Include(ps => ps.Service!)
                     .ThenInclude(s => s.Category)
                     .ToList();

                var categories = providerServices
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
                    .GroupBy(c => c.CategoryId)
                    .Select(g => g.First())
                    .ToList();

                var services = providerServices
                    .Where(ps => ps.Service != null)
                    .Select(ps => new ServiceViewModel
                    {
                        ServiceId = ps.ServiceId,
                        ServiceName = ps.Service != null ? ps.Service.ServiceName : string.Empty,
                        CategoryId = ps.Service != null ? ps.Service.CategoryId : null,
                        IsActive = ps.IsActive
                    })
                    .ToList();

                item.Categories = categories;
                item.Services = services;
            }

            return list;
        }

        public ProviderProfile? GetProviderById(int id)
        {
            return _context.ProviderProfiles.FirstOrDefault(x => x.ProviderId == id);
        }

        public void UpdateProvider(ProviderProfile provider)
        {
            _context.ProviderProfiles.Update(provider);
            _context.SaveChanges();
        }

        // =========================
        // BOOKINGS
        // =========================

        public List<BookingViewModel> GetAllBookings()
        {
            // Use left joins so bookings without provider/payment/service/user still appear
            return (from booking in _context.Bookings
                    join user in _context.AppUsers on booking.UserId equals user.UserId into uj
                    from user in uj.DefaultIfEmpty()

                    join provider in _context.ProviderProfiles on booking.ProviderId equals provider.ProviderId into pj
                    from provider in pj.DefaultIfEmpty()

                    join providerUser in _context.AppUsers on provider != null ? provider.UserId : 0 equals providerUser.UserId into puj
                    from providerUser in puj.DefaultIfEmpty()

                    join service in _context.Services on booking.ServiceId equals service.ServiceId into sj
                    from service in sj.DefaultIfEmpty()

                    join payment in _context.Payments on booking.BookingId equals payment.BookingId into payj
                    from payment in payj.DefaultIfEmpty()

                    select new BookingViewModel
                    {
                        BookingId = booking.BookingId,
                        UserName = user != null ? user.FullName ?? string.Empty : string.Empty,
                        ProviderName = providerUser != null ? providerUser.FullName ?? string.Empty : string.Empty,
                        ServiceName = service != null ? service.ServiceName ?? string.Empty : string.Empty,
                        ServiceDate = booking.ServiceDate,
                        ServiceTime = booking.ServiceTime,
                        TotalAmount = booking.TotalAmount,
                        BookingStatus = booking.BookingStatus ?? string.Empty,
                        PaymentStatus = payment != null ? payment.PaymentStatus ?? string.Empty : string.Empty
                    }).ToList();
        }

        // ✅ ADDED (IMPORTANT)
        public BookingViewModel? GetBookingById(int id)
        {
            // Left-join variant so bookings without linked entities are still returned
            return (from booking in _context.Bookings
                    join user in _context.AppUsers on booking.UserId equals user.UserId into uj
                    from user in uj.DefaultIfEmpty()

                    join provider in _context.ProviderProfiles on booking.ProviderId equals provider.ProviderId into pj
                    from provider in pj.DefaultIfEmpty()

                    join providerUser in _context.AppUsers on provider != null ? provider.UserId : 0 equals providerUser.UserId into puj
                    from providerUser in puj.DefaultIfEmpty()

                    join service in _context.Services on booking.ServiceId equals service.ServiceId into sj
                    from service in sj.DefaultIfEmpty()

                    join payment in _context.Payments on booking.BookingId equals payment.BookingId into payj
                    from payment in payj.DefaultIfEmpty()

                    where booking.BookingId == id

                    select new BookingViewModel
                    {
                        BookingId = booking.BookingId,
                        UserName = user != null ? user.FullName ?? string.Empty : string.Empty,
                        ProviderName = providerUser != null ? providerUser.FullName ?? string.Empty : string.Empty,
                        ServiceName = service != null ? service.ServiceName ?? string.Empty : string.Empty,
                        ServiceDate = booking.ServiceDate,
                        ServiceTime = booking.ServiceTime,
                        TotalAmount = booking.TotalAmount,
                        BookingStatus = booking.BookingStatus ?? string.Empty,
                        PaymentStatus = payment != null ? payment.PaymentStatus ?? string.Empty : string.Empty
                    }).FirstOrDefault();
        }

        // ✅ ADDED (IMPORTANT)
        public void CancelBooking(int id)
        {
            var booking = _context.Bookings.FirstOrDefault(x => x.BookingId == id);

            if (booking != null)
            {
                booking.BookingStatus = "Cancelled";
                _context.SaveChanges();
            }
        }

        // =========================
        // PAYMENTS
        // =========================

        public List<PaymentViewModel> GetAllPayments()
        {
            return (from payment in _context.Payments
                    join booking in _context.Bookings
                    on payment.BookingId equals booking.BookingId

                    join user in _context.AppUsers
                    on booking.UserId equals user.UserId

                    select new PaymentViewModel
                    {
                        PaymentId = payment.PaymentId,
                        BookingId = booking.BookingId,
                        UserName = user.FullName ?? string.Empty,
                        Amount = payment.Amount,
                        PaymentMethod = payment.PaymentMethod,
                        PaymentStatus = payment.PaymentStatus,
                        TransactionId = payment.TransactionId,
                        PaymentDate = payment.PaymentDate
                    }).ToList();
        }

        // =========================
        // REVIEWS
        // =========================

        public List<ReviewViewModel> GetAllReviews()
        {
            return (from review in _context.Reviews
                    join user in _context.AppUsers
                    on review.UserId equals user.UserId

                    join provider in _context.ProviderProfiles
                    on review.ProviderId equals provider.ProviderId

                    join providerUser in _context.AppUsers
                    on provider.UserId equals providerUser.UserId

                    select new ReviewViewModel
                    {
                        ReviewId = review.ReviewId,
                        UserName = user.FullName ?? string.Empty,
                        ProviderName = providerUser.FullName ?? string.Empty,
                        Rating = review.Rating,
                        ReviewText = review.ReviewText,
                        ReviewDate = review.ReviewDate
                    }).ToList();
        }

        // =========================
        // COMPLAINTS
        // =========================

        public List<ComplaintViewModel> GetAllComplaints()
        {
            return (from complaint in _context.Complaints
                    join user in _context.AppUsers
                    on complaint.UserId equals user.UserId

                    select new ComplaintViewModel
                    {
                        ComplaintId = complaint.ComplaintId,
                        BookingId = complaint.BookingId,
                        UserName = user.FullName ?? string.Empty,
                        ComplaintText = complaint.ComplaintText,
                        ComplaintStatus = complaint.ComplaintStatus,
                        ComplaintDate = complaint.ComplaintDate
                    }).ToList();
        }

        // =========================
        // COUPONS
        // =========================

        public List<CouponViewModel> GetAllCoupons()
        {
            return _context.CouponMasters.Select(x => new CouponViewModel
            {
                CouponId = x.CouponId,
                CouponCode = x.CouponCode,
                DiscountPercent = x.DiscountPercent,
                ExpiryDate = x.ExpiryDate,
                IsActive = x.IsActive
            }).ToList();
        }

        // =========================
        // NOTIFICATIONS
        // =========================

        public int GetUnreadNotificationCount()
        {
            // Count only admin-related notifications (complaint, fraud, contact)
            return _context.Notifies
                .Where(n => n.NotificationText != null && (
                    n.NotificationText.ToLower().Contains("complaint") ||
                    n.NotificationText.ToLower().Contains("fraud") ||
                    n.NotificationText.ToLower().Contains("contact")
                ))
                .Count(x => x.IsRead == false);
        }

        // =========================
        // REPORTS
        // =========================

        public ReportViewModel GetReportsData()
        {
            return new ReportViewModel
            {
                TotalBookings = _context.Bookings.Count(),
                TotalUsers = _context.AppUsers.Count(x => x.Role == "User"),
                TotalProviders = _context.AppUsers.Count(x => x.Role == "Provider"),

                TotalRevenue =
                    _context.Payments.Where(x => x.PaymentStatus == "Paid")
                    .Sum(x => (decimal?)x.Amount) ?? 0,

                PendingComplaints =
                    _context.Complaints.Count(x => x.ComplaintStatus == "Pending"),

                FraudAlerts = _context.FraudDetections.Count()
            };
        }

        // =========================
        // FRAUDS
        // =========================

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
                        Status = fraud.IsBlocked == true ? "Blocked" : "Resolved",
                        DetectedDate = fraud.CreatedDate
                    }).ToList();
        }

        // =========================
        // CATEGORIES
        // =========================

        public List<CategoryViewModel> GetAllCategories()
        {
            return _context.Categories.Select(category => new CategoryViewModel
            {
                CategoryId = category.CategoryId,
                CategoryName = category.CategoryName ?? string.Empty,
                CategoryImage = category.CategoryImage ?? string.Empty,
                IsActive = category.IsActive ?? false
            }).ToList();
        }

        public void AddCategory(Category category)
        {
            _context.Categories.Add(category);
            _context.SaveChanges();
        }

        public Category? GetCategoryById(int id)
        {
            return _context.Categories.FirstOrDefault(x => x.CategoryId == id);
        }

        public void UpdateCategory(Category category)
        {
            _context.Categories.Update(category);
            _context.SaveChanges();
        }

        public void DeleteCategory(int id)
        {
            var category = _context.Categories.Find(id);

            if (category != null)
            {
                _context.Categories.Remove(category);
                _context.SaveChanges();
            }
        }

        public List<Category> GetCategories()
        {
            return _context.Categories.ToList();
        }

        // =========================
        // SERVICES
        // =========================

        public List<ServiceViewModel> GetAllServices()
        {
            return (from service in _context.Services
                    join category in _context.Categories
                    on service.CategoryId equals category.CategoryId

                    select new ServiceViewModel
                    {
                        ServiceId = service.ServiceId,
                        CategoryId = category.CategoryId,
                        CategoryName = category.CategoryName ?? string.Empty,
                        ServiceName = service.ServiceName ?? string.Empty,
                        Description = service.Description ?? string.Empty,
                        Price = service.Price,
                        ServiceImage = service.ServiceImage ?? string.Empty,
                        IsActive = service.IsActive ?? false
                    }).ToList();
        }

        public void AddService(Service service)
        {
            _context.Services.Add(service);
            _context.SaveChanges();
        }

        public Service? GetServiceById(int id)
        {
            return _context.Services.FirstOrDefault(x => x.ServiceId == id);
        }

        public void UpdateService(Service service)
        {
            _context.Services.Update(service);
            _context.SaveChanges();
        }

        public void DeleteService(int id)
        {
            var service = _context.Services.Find(id);

            if (service != null)
            {
                _context.Services.Remove(service);
                _context.SaveChanges();
            }
        }
    }
}