
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

using LibraryManagementPortal.Data;
using LibraryManagementPortal.Interfaces;
using LibraryManagementPortal.Models;
using LibraryManagementPortal.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
});

// ==========================================
// 1. MVC SERVICES
// ==========================================

builder.Services.AddControllersWithViews();


// ==========================================
// 2. DATABASE CONNECTION
// ==========================================

builder.Services.AddScoped<DbConnection>();


// ==========================================
// 3. REPOSITORY PATTERN
// ==========================================

// User Repository
builder.Services.AddScoped<IUserRepository, UserRepository>();

// Admin Repository
builder.Services.AddScoped<IAdminRepository, AdminRepository>();


// ==========================================
// 4. PASSWORD HASHER
// ==========================================

builder.Services.AddScoped<
    IPasswordHasher<ApplicationUser>,
    PasswordHasher<ApplicationUser>>();


// ==========================================
// 5. COOKIE AUTHENTICATION
// ==========================================

builder.Services.AddAuthentication(
    CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";

        options.AccessDeniedPath = "/Account/Login";

        options.ExpireTimeSpan = TimeSpan.FromDays(7);

        options.SlidingExpiration = true;

        options.Cookie.HttpOnly = true;

        options.Cookie.IsEssential = true;

        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;

        options.Cookie.Name = "LibraryPortal.Auth";
    });


// ==========================================
// 6. AUTHORIZATION
// ==========================================

builder.Services.AddAuthorization();


// ==========================================
// 7. BUILD APPLICATION
// ==========================================

var app = builder.Build();


// ==========================================
// 8. ERROR HANDLING
// ==========================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}


// ==========================================
// 9. MIDDLEWARE PIPELINE
// ==========================================

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

// Authentication must come before Authorization
app.UseAuthentication();

app.UseAuthorization();


// ==========================================
// 10. DEFAULT ROUTE
// ==========================================

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");


// ==========================================
// 11. RUN APPLICATION
// ==========================================

app.Run();

