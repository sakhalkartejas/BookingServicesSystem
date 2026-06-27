using BookingService.DAL;
using BookingService.DAL.Interfaces;
using BookingService.Models;
using Microsoft.AspNetCore.Mvc;

namespace BookingService.UI.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ICategoryRepository _categoryRepository;

        public HomeController(
            AppDbContext context,
            ICategoryRepository categoryRepository)
        {
            _context = context;
            _categoryRepository = categoryRepository;
        }

        public IActionResult Index()
        {
            try
            {
                // Use repository to get all categories so Home shows same set as Dashboard
                var categories = _categoryRepository.GetAllCategories() ?? Enumerable.Empty<Category>();

                return View(categories.ToList());
            }
            catch (Exception)
            {
                // If database is not available or another error occurs, return an empty list
                // so the home page still renders.
                return View(new List<Category>());
            }
        }

        public IActionResult Contact()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Contact(BookingService.DAL.ContactMessage model)
        {
            if (model == null)
            {
                TempData["error"] = "Invalid data.";
                return RedirectToAction("Contact");
            }

            // Basic validation
            if (string.IsNullOrWhiteSpace(model.FullName) || string.IsNullOrWhiteSpace(model.Email) || string.IsNullOrWhiteSpace(model.Message))
            {
                TempData["error"] = "Please provide your name, email and message.";
                return RedirectToAction("Contact");
            }

            model.CreatedDate = DateTime.Now;

            _context.ContactMessages.Add(model);
            _context.SaveChanges();

            // Notify all admins about the new contact message
            try
            {
                var adminUserIds = _context.AppUsers
                    .Where(u => u.Role != null && u.Role.ToLower() == "admin")
                    .Select(u => u.UserId)
                    .ToList();

                foreach (var aid in adminUserIds)
                {
                    var notify = new Notify
                    {
                        UserId = aid,
                        NotificationText = $"Contact: {model.FullName} ({model.Email}) - { (string.IsNullOrWhiteSpace(model.Subject) ? "No subject" : model.Subject) }",
                        NotificationDate = DateTime.Now,
                        IsRead = false
                    };

                    _context.Notifies.Add(notify);
                }

                _context.SaveChanges();
            }
            catch
            {
                // Do not block user flow if notifications fail
            }

            TempData["success"] = "Message sent successfully.";

            return RedirectToAction("Contact");
        }
    }
}