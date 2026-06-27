using BookingService.DAL.Interfaces;
using BookingService.Models;
using BookingService.UI.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace BookingService.UI.Controllers
{
    public class AuthController : Controller
    {
        private readonly IUserRepository _userRepository;

        public AuthController(IUserRepository userRepository)
        {
            _userRepository = userRepository;
        }

        // ================= REGISTER =================

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // CHECK EMAIL
            if (_userRepository.EmailExists(model.Email ?? string.Empty))
            {
                ViewBag.Error = "Email already exists";

                return View(model);
            }

            // CREATE USER
            AppUser user = new AppUser()
            {
                FullName = model.FullName ?? string.Empty,
                Email = model.Email ?? string.Empty,
                PasswordHash = model.Password ?? string.Empty,
                Role = model.Role,
                Status = "Active",
                CreatedDate = DateTime.Now
            };

            _userRepository.RegisterUser(user);

            // SUCCESS MESSAGE - redirect to Login with explicit flag so the login page
            // only shows the signup success popup immediately after registration.
            TempData["Success"] = true;

            return RedirectToAction("Login", new { signup = true });
        }

        // ================= LOGIN =================

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            // If the user is already authenticated, ensure session is populated and redirect to returnUrl or dashboard.
            if (HttpContext.User?.Identity?.IsAuthenticated == true)
            {
                // If session lost (e.g. cookie persisted but server session expired)
                // restore important values from claims so downstream pages that rely on session work correctly.
                if (!HttpContext.Session.GetInt32("UserId").HasValue)
                {
                    var idClaim = HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                    if (int.TryParse(idClaim, out var restoredId))
                    {
                        HttpContext.Session.SetInt32("UserId", restoredId);
                        HttpContext.Session.SetString("Name", HttpContext.User.Identity?.Name ?? string.Empty);
                        var roleClaim = HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;
                        HttpContext.Session.SetString("Role", roleClaim);
                        var emailClaim = HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value ?? string.Empty;
                        HttpContext.Session.SetString("ProfileImage", emailClaim);
                    }
                }

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                var role = HttpContext.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;
                if (role == "Admin") return RedirectToAction("Dashboard", "Admin");
                if (role == "Provider") return RedirectToAction("Dashboard", "Provider");
                return RedirectToAction("Dashboard", "User");
            }

            // Not authenticated: always render login view and preserve returnUrl so POST can redirect after success.
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values.SelectMany(v => v.Errors);
                    foreach (var error in errors)
                    {
                        ViewBag.Error = error.ErrorMessage;
                    }
                    return View(model);
                }

                // CHECK USER
                var user =
                    _userRepository.ValidateUser(
                        model.Email ?? string.Empty,
                        model.Password ?? string.Empty);

                // INVALID LOGIN
                if (user == null)
                {
                    ViewBag.Error = "Credentials Not Found! Please Sign Up First";
                    return View(model);
                }

                // BLOCKED USER
                if (user.Status == "Blocked")
                {
                    ViewBag.Error = "Your account is blocked";
                    return View(model);
                }

                // SESSION
                HttpContext.Session.SetInt32(
                    "UserId",
                    user.UserId);

                HttpContext.Session.SetString(
                    "Name",
                    user.FullName ?? ""
                );

                HttpContext.Session.SetString(
                    "Role",
                    user.Role ?? ""
                );

                HttpContext.Session.SetString(
                    "ProfileImage",
                    user.ProfileImage ?? ""
                );

                // Sign in using cookie authentication so [Authorize] works
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                    new Claim(ClaimTypes.Name, user.FullName ?? string.Empty),
                    new Claim(ClaimTypes.Role, user.Role ?? string.Empty),
                    new Claim(ClaimTypes.Email, user.Email ?? string.Empty)
                };

                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

                // If a returnUrl was provided, redirect there (only if local)
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                // ROLE BASED REDIRECT as fallback
                if (user.Role == "Admin")
                    return RedirectToAction("Dashboard", "Admin");

                if (user.Role == "Provider")
                    return RedirectToAction("Dashboard", "Provider");

                return RedirectToAction("Dashboard", "User");
            }
            catch (Exception ex)
            {
                ViewBag.Error = $"An error occurred: {ex.Message}";
                return View(model);
            }
        }

        // ================= FORGOT PASSWORD =================

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ForgotPassword(
            ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // CHECK EMAIL
            var user =
                _userRepository.GetUserByEmail(model.Email ?? string.Empty);

            if (user == null)
            {
                ViewBag.Error = "Email not found";

                return View(model);
            }

            TempData["ForgotSuccess"] = true;

            return RedirectToAction(
                "ResetPassword",
                new { email = model.Email });
        }

        // ================= RESET PASSWORD =================

        [HttpGet]
        public IActionResult ResetPassword(string email)
        {
            if (string.IsNullOrEmpty(email))
                return RedirectToAction("ForgotPassword");

            ResetPasswordViewModel vm =
                new ResetPasswordViewModel();

            vm.Email = email;

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ResetPassword(
            ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // FIND USER
            var user =
                _userRepository.GetUserByEmail(model.Email ?? string.Empty);

            if (user == null)
            {
                ViewBag.Error = "User not found";

                return View(model);
            }

            // UPDATE PASSWORD
            user.PasswordHash = model.NewPassword ?? string.Empty;

            _userRepository.UpdateUser(user);

            // SUCCESS MESSAGE
            TempData["ResetSuccess"] = true;

            return RedirectToAction("Login");
        }

        // ================= LOGOUT =================

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();

            return RedirectToAction("Index","Home");
        }
    }
}