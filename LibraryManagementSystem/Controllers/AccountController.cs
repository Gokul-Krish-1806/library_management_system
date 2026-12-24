using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using LibraryManagementPortal.Models;
using LibraryManagementPortal.ViewModels;
using LibraryManagementPortal.Interfaces;

namespace LibraryManagementPortal.Controllers
{
    public class AccountController : Controller
    {
        private readonly IUserRepository _userRepository;
        private readonly IAdminRepository _adminRepository;
        private readonly IPasswordHasher<ApplicationUser> _passwordHasher;

        public AccountController(
            IUserRepository userRepository,
            IAdminRepository adminRepository,
            IPasswordHasher<ApplicationUser> passwordHasher)
        {
            _userRepository = userRepository;
            _adminRepository = adminRepository;
            _passwordHasher = passwordHasher;
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Admin"))
                    return RedirectToAction("Index", "Admin");
                if (User.IsInRole("Student"))
                    return RedirectToAction("Index", "Student");
            }
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string username = model.Username.Trim();

            AdminAccount? admin = await _adminRepository.GetAdminByUsernameAsync(username);
            if (admin != null)
            {
                if (!admin.IsActive || !string.Equals(admin.Role, "Admin", StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError(string.Empty, "Invalid username or password.");
                    return View(model);
                }

                var adminIdentityUser = new ApplicationUser
                {
                    UserId = admin.AdminId,
                    Username = admin.Username,
                    Email = admin.Email,
                    FirstName = admin.FirstName,
                    Role = "Admin"
                };

                PasswordVerificationResult adminResult = _passwordHasher.VerifyHashedPassword(
                    adminIdentityUser, admin.PasswordHash, model.Password);

                if (adminResult == PasswordVerificationResult.Failed)
                {
                    ModelState.AddModelError(string.Empty, "Invalid username or password.");
                    return View(model);
                }

                if (adminResult == PasswordVerificationResult.SuccessRehashNeeded)
                {
                    string newAdminHash = _passwordHasher.HashPassword(adminIdentityUser, model.Password);
                    await _adminRepository.UpdateAdminPasswordHashAsync(admin.AdminId, newAdminHash);
                }

                var adminClaims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, admin.AdminId.ToString()),
                    new Claim(ClaimTypes.Name, admin.Username),
                    new Claim(ClaimTypes.Email, admin.Email),
                    new Claim(ClaimTypes.Role, "Admin"),
                    new Claim(ClaimTypes.GivenName, admin.FirstName)
                };

                var adminIdentity = new ClaimsIdentity(adminClaims, CookieAuthenticationDefaults.AuthenticationScheme);
                var adminPrincipal = new ClaimsPrincipal(adminIdentity);
                var adminAuthProps = new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(7) : null,
                    AllowRefresh = true
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    adminPrincipal,
                    adminAuthProps);

                return RedirectToAction("Index", "Admin");
            }

            ApplicationUser? user = await _userRepository.GetByUsernameAsync(username);
            if (user == null || !user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return View(model);
            }

            PasswordVerificationResult result = _passwordHasher.VerifyHashedPassword(
                user, user.PasswordHash, model.Password);

            if (result == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
                return View(model);
            }

            bool isStudent = string.Equals(user.Role, "Student", StringComparison.OrdinalIgnoreCase);
            bool isAdmin = string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase);

            if (!isStudent && !isAdmin)
            {
                ModelState.AddModelError(string.Empty, "Invalid account role.");
                return View(model);
            }

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                string newPasswordHash = _passwordHasher.HashPassword(user, model.Password);
                await _userRepository.UpdatePasswordHashAsync(user.UserId, newPasswordHash);
            }

            string normalizedRole = isAdmin ? "Admin" : "Student";

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, normalizedRole),
                new Claim(ClaimTypes.GivenName, user.FirstName)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var authenticationProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(7) : null,
                AllowRefresh = true
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                authenticationProperties);

            if (isAdmin)
                return RedirectToAction("Index", "Admin");

            return RedirectToAction("Index", "Student");
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Register()
        {
            await LoadLocationDropdownsAsync(null, null);
            return View(new RegistrationViewModel { Role = "Student" });
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> GetCities(string stateName)
        {
            if (string.IsNullOrWhiteSpace(stateName))
                return Json(Array.Empty<string>());

            var cities = await _userRepository.GetCitiesByStateAsync(stateName.Trim());
            return Json(cities);
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> CheckField(string fieldName, string value)
        {
            if (string.IsNullOrWhiteSpace(fieldName) || string.IsNullOrWhiteSpace(value))
                return Json(new { exists = false });

            string normalized = fieldName.Trim();
            if (!normalized.Equals("PhoneNumber", StringComparison.OrdinalIgnoreCase) &&
                !normalized.Equals("Email", StringComparison.OrdinalIgnoreCase) &&
                !normalized.Equals("Username", StringComparison.OrdinalIgnoreCase))
            {
                return Json(new { exists = false });
            }

            bool exists = await _userRepository.FieldExistsAsync(normalized, value.Trim());
            return Json(new { exists });
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegistrationViewModel model)
        {
            ModelState.Remove(nameof(model.Role));
            model.Role = "Student";

            if (model.DateOfBirth.HasValue)
                ValidateDateOfBirth(model.DateOfBirth.Value);

            if (!ModelState.IsValid)
            {
                await LoadLocationDropdownsAsync(model.State, model.City);
                return View(model);
            }

            string username = model.Username.Trim();
            string email = model.Email.Trim();
            string firstName = model.FirstName.Trim();
            string lastName = model.LastName.Trim();
            string phoneNumber = model.PhoneNumber.Trim();
            string state = model.State.Trim();
            string city = model.City.Trim();

            if (await _userRepository.FieldExistsAsync("PhoneNumber", phoneNumber))
            {
                ModelState.AddModelError(nameof(model.PhoneNumber), "This phone number is already registered.");
                await LoadLocationDropdownsAsync(state, city);
                return View(model);
            }

            if (await _userRepository.FieldExistsAsync("Email", email))
            {
                ModelState.AddModelError(nameof(model.Email), "This email address is already registered.");
                await LoadLocationDropdownsAsync(state, city);
                return View(model);
            }

            if (await _userRepository.FieldExistsAsync("Username", username))
            {
                ModelState.AddModelError(nameof(model.Username), "This username is already taken.");
                await LoadLocationDropdownsAsync(state, city);
                return View(model);
            }

            ApplicationUser student = new ApplicationUser
            {
                FirstName = firstName,
                LastName = lastName,
                DateOfBirth = model.DateOfBirth!.Value.Date,
                Gender = model.Gender,
                PhoneNumber = phoneNumber,
                Email = email,
                Address = model.Address.Trim(),
                State = state,
                City = city,
                Username = username,
                Role = "Student",
                IsActive = true
            };

            student.PasswordHash = _passwordHasher.HashPassword(student, model.Password);

            UserCreateResult result = await _userRepository.CreateAsync(student);

            if (AddDuplicateFieldError(result.ResultCode))
            {
                await LoadLocationDropdownsAsync(state, city);
                return View(model);
            }

            if (result.ResultCode == "SUCCESS")
            {
                TempData["SuccessMessage"] = "Registration completed successfully. Please login.";
                return RedirectToAction(nameof(Login));
            }

            ModelState.AddModelError(string.Empty, $"Registration failed ({result.ResultCode}).");
            await LoadLocationDropdownsAsync(state, city);
            return View(model);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> CreateAdmin()
        {
            await LoadLocationDropdownsAsync(null, null);
            return View(new RegistrationViewModel { Role = "Admin" });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAdmin(RegistrationViewModel model)
        {
            ModelState.Remove(nameof(model.Role));
            model.Role = "Admin";

            if (model.DateOfBirth.HasValue)
                ValidateDateOfBirth(model.DateOfBirth.Value);

            if (!ModelState.IsValid)
            {
                await LoadLocationDropdownsAsync(model.State, model.City);
                return View(model);
            }

            string firstName = model.FirstName.Trim();
            string lastName = model.LastName.Trim();
            string phoneNumber = model.PhoneNumber.Trim();
            string email = model.Email.Trim();
            string address = model.Address.Trim();
            string state = model.State.Trim();
            string city = model.City.Trim();
            string username = model.Username.Trim();

            if (await _userRepository.FieldExistsAsync("PhoneNumber", phoneNumber))
            {
                ModelState.AddModelError(nameof(model.PhoneNumber), "This phone number is already registered.");
                await LoadLocationDropdownsAsync(state, city);
                return View(model);
            }

            if (await _userRepository.FieldExistsAsync("Email", email))
            {
                ModelState.AddModelError(nameof(model.Email), "This email address is already registered.");
                await LoadLocationDropdownsAsync(state, city);
                return View(model);
            }

            if (await _userRepository.FieldExistsAsync("Username", username))
            {
                ModelState.AddModelError(nameof(model.Username), "This username is already taken.");
                await LoadLocationDropdownsAsync(state, city);
                return View(model);
            }

            ApplicationUser admin = new ApplicationUser
            {
                FirstName = firstName,
                LastName = lastName,
                DateOfBirth = model.DateOfBirth!.Value.Date,
                Gender = model.Gender,
                PhoneNumber = phoneNumber,
                Email = email,
                Address = address,
                State = state,
                City = city,
                Username = username,
                Role = "Admin",
                IsActive = true
            };

            admin.PasswordHash = _passwordHasher.HashPassword(admin, model.Password);

            UserCreateResult result = await _userRepository.CreateAsync(admin);

            if (AddDuplicateFieldError(result.ResultCode))
            {
                await LoadLocationDropdownsAsync(state, city);
                return View(model);
            }

            if (result.ResultCode == "SUCCESS")
            {
                TempData["SuccessMessage"] = "New Admin account created successfully.";
                return RedirectToAction(nameof(CreateAdmin));
            }

            ModelState.AddModelError(string.Empty, $"Admin creation failed ({result.ResultCode}).");
            await LoadLocationDropdownsAsync(state, city);
            return View(model);
        }

        private async Task LoadLocationDropdownsAsync(string? selectedState, string? selectedCity)
        {
            ViewBag.States = await _userRepository.GetStatesAsync();
            ViewBag.Cities = string.IsNullOrWhiteSpace(selectedState)
                ? Array.Empty<string>()
                : await _userRepository.GetCitiesByStateAsync(selectedState.Trim());
            ViewBag.SelectedCity = selectedCity;
        }

        private bool AddDuplicateFieldError(string resultCode)
        {
            string? fieldName = resultCode switch
            {
                "PHONE_EXISTS" => nameof(RegistrationViewModel.PhoneNumber),
                "EMAIL_EXISTS" => nameof(RegistrationViewModel.Email),
                "USERNAME_EXISTS" => nameof(RegistrationViewModel.Username),
                _ => null
            };

            if (fieldName == null)
                return false;

            string errorMessage = resultCode switch
            {
                "PHONE_EXISTS" => "This phone number is already registered.",
                "EMAIL_EXISTS" => "This email address is already registered.",
                "USERNAME_EXISTS" => "This username is already taken.",
                _ => "This value already exists."
            };

            ModelState.AddModelError(fieldName, errorMessage);
            return true;
        }

        private void ValidateDateOfBirth(DateTime dateOfBirth)
        {
            DateTime dob = dateOfBirth.Date;
            DateTime today = DateTime.Today;

            if (dob > today)
            {
                ModelState.AddModelError(
                    nameof(RegistrationViewModel.DateOfBirth),
                    "Date of birth cannot be in the future.");
                return;
            }

            int age = today.Year - dob.Year;
            if (dob > today.AddYears(-age))
                age--;

            if (age < 18)
            {
                ModelState.AddModelError(
                    nameof(RegistrationViewModel.DateOfBirth),
                    "You must be at least 18 years old.");
            }
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }
    }
}