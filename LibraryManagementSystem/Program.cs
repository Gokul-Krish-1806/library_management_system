
using LibraryManagementPortal.Data;
using LibraryManagementPortal.Interfaces;
using LibraryManagementPortal.Models;
using LibraryManagementPortal.Repositories;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. MVC SERVICES
// ==========================================

builder.Services.AddControllersWithViews();

// ==========================================
// 2. ANTIFORGERY CONFIGURATION
// ==========================================

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
});

// ==========================================
// 3. DATABASE CONNECTION
// ==========================================

builder.Services.AddScoped<DbConnection>();

// ==========================================
// 4. REPOSITORY PATTERN - DEPENDENCY INJECTION
// ==========================================

builder.Services.AddScoped<IUserRepository, UserRepository>();

builder.Services.AddScoped<IAdminRepository, AdminRepository>();

builder.Services.AddScoped<IStudentRepository, StudentRepository>();

// ==========================================
// 5. PASSWORD HASHER
// ==========================================

builder.Services.AddScoped<
    IPasswordHasher<ApplicationUser>,
    PasswordHasher<ApplicationUser>>();

// ==========================================
// 6. COOKIE AUTHENTICATION
// ==========================================

builder.Services.AddAuthentication(
    CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";

        options.AccessDeniedPath =
            "/Home/HandleStatusCode?code=403";

        options.ExpireTimeSpan = TimeSpan.FromDays(7);

        options.SlidingExpiration = true;

        options.Cookie.HttpOnly = true;

        options.Cookie.IsEssential = true;

        options.Cookie.SecurePolicy =
            CookieSecurePolicy.Always;

        options.Cookie.Name = "LibraryPortal.Auth";

        // Return 401 instead of redirecting to Login
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode =
                StatusCodes.Status401Unauthorized;

            return Task.CompletedTask;
        };

        // Return 403 instead of redirecting to AccessDeniedPath
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode =
                StatusCodes.Status403Forbidden;

            return Task.CompletedTask;
        };
    });

// ==========================================
// 7. AUTHORIZATION
// ==========================================

builder.Services.AddAuthorization();

// ==========================================
// 8. BUILD APPLICATION
// ==========================================

var app = builder.Build();

// ==========================================
// 9. ERROR HANDLING
// ==========================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

// Handle HTTP status codes
app.UseStatusCodePagesWithReExecute(
    "/Home/HandleStatusCode",
    "?code={0}");

// ==========================================
// 10. MIDDLEWARE PIPELINE
// ==========================================

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

// Authentication must come before Authorization
app.UseAuthentication();

app.UseAuthorization();

// ==========================================
// 11. DEFAULT ROUTE
// ==========================================

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// ==========================================
// 12. RUN APPLICATION
// ==========================================

app.Run();
