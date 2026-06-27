using BookingService.DAL;
using BookingService.DAL.Implementations;
using BookingService.DAL.Interfaces;
using BookingService.Services;
using BookingService.UI.Services;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using BookingService.UI.Hubs;


var builder = WebApplication.CreateBuilder(args);

// DATABASE
var defaultConn = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (string.IsNullOrEmpty(defaultConn))
        options.UseInMemoryDatabase("DevDb");
    else
        options.UseSqlServer(defaultConn);
});

// MVC
builder.Services.AddControllersWithViews();

// Add distributed memory cache required by session
builder.Services.AddDistributedMemoryCache();

// SESSION (IMPORTANT CONFIG FIX)
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    // Ensure session cookie is only sent over HTTPS and allow cross-site when required (e.g. webviews)
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.None;
});

// ACCESSOR
builder.Services.AddHttpContextAccessor();

// REPOSITORIES
builder.Services.AddScoped<IUserRepository,UserRepository>();
builder.Services.AddScoped<IAdminRepository, AdminRepository>();
builder.Services.AddScoped<IUserDashboardRepository, UserDashboardRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<IServiceRepository,ServiceRepository>();
builder.Services.AddTransient<EmailService>();
builder.Services.AddSignalR();
// Notification service (writes DB and pushes SignalR)
builder.Services.AddScoped<NotificationService>();


// In development, default to a pickup directory only when not explicitly configured.
// This allows tests to enable real SMTP via appsettings or user-secrets.
if (builder.Environment.IsDevelopment())
{
    // If SMTP credentials are present (user configured), prefer real SMTP for development.
    var smtpEmail = builder.Configuration["Smtp:Email"]; 
    var smtpPassword = builder.Configuration["Smtp:Password"]; 

    if (!string.IsNullOrEmpty(smtpEmail) && !string.IsNullOrEmpty(smtpPassword))
    {
        // user provided credentials -> do not use pickup directory
        builder.Configuration["Smtp:UsePickupDirectory"] = "false";
    }
    else
    {
        // no credentials -> default to pickup directory so development doesn't try to send external mail
        if (string.IsNullOrEmpty(builder.Configuration["Smtp:UsePickupDirectory"]))
            builder.Configuration["Smtp:UsePickupDirectory"] = "true";

        if (string.IsNullOrEmpty(builder.Configuration["Smtp:PickupDirectory"]))
            builder.Configuration["Smtp:PickupDirectory"] = Path.Combine(Directory.GetCurrentDirectory(), "Emails");
    }
}

// Configure cookie authentication as the default scheme so [Authorize] works
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // Redirect to the login page when an unauthenticated user tries to access a protected resource
        options.LoginPath = "/Auth/Login";
        options.AccessDeniedPath = "/Auth/Login";
        options.Cookie.Name = "BookingServiceAuth";
        // Ensure auth cookie is only sent over HTTPS and compatible with cross-site use if necessary
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.None;
    });

builder.Services.AddAuthorization();

builder.Services.AddSingleton<IUserIdProvider, CustomUserIdProvider>();


var app = builder.Build();

// ERROR HANDLING
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// PIPELINE ORDER (VERY IMPORTANT)
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

// ADD THIS (even if not using Identity fully)
app.UseAuthentication();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<NotificationHub>("/notificationHub");
app.MapHub<ChatHub>("/chatHub");
app.MapHub<SendLocationHub>("/sendLocationHub");

app.Run();