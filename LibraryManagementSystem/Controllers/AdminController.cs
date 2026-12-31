using LibraryManagementPortal.Interfaces;
using LibraryManagementPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace LibraryManagementPortal.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IAdminRepository _adminRepository;
        private readonly IWebHostEnvironment _environment;
        private readonly IStudentRepository _studentRepository;

        public AdminController(
            IAdminRepository adminRepository,
            IWebHostEnvironment environment,
            IStudentRepository studentRepository)
        {
            _adminRepository = adminRepository;
            _environment = environment;
            _studentRepository = studentRepository;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveBookRequest(
            int requestId, DateTime dueDate, string? remarks)
        {
            if (dueDate == default || dueDate.Date < DateTime.Today)
            {
                TempData["ErrorMessage"] = "Due date cannot be earlier than today.";
                return RedirectToAction(nameof(Index), new { tab = "requests" });
            }

            try
            {
                await _adminRepository.ApproveBookRequestAsync(requestId, dueDate, remarks);
                TempData["SuccessMessage"] = "Request approved and book issued.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { tab = "requests" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnBookRequest(int requestId)
        {
            try
            {
                await _adminRepository.ReturnBookRequestAsync(requestId);
                TempData["SuccessMessage"] = "Book returned and request status updated.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { tab = "requests" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectBookRequest(
            int requestId, string? remarks)
        {
            try
            {
                await _adminRepository.RejectBookRequestAsync(requestId, remarks);
                TempData["SuccessMessage"] = "Request rejected.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { tab = "requests" });
        }

        // Dashboard

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Index(string tab = "dashboard", string? fineFilter = null, int page = 1)
        {
            Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
            Response.Headers["Pragma"] = "no-cache";
            Response.Headers["Expires"] = "0";

            ViewBag.ActiveTab = string.Equals(
                tab, "access", StringComparison.OrdinalIgnoreCase)
                ? "dashboard"
                : tab;
            ViewBag.FineFilter = fineFilter?.ToLowerInvariant() switch
            {
                "paid" => "paid",
                "pending" => "pending",
                _ => "history"
            };

            var vm = await _adminRepository.GetDashboardAsync();

            if (string.Equals(tab, "requests", StringComparison.OrdinalIgnoreCase))
            {
                var requestsPage = await _adminRepository.GetBookRequestsPageAsync(page, 10);
                vm.BookRequests = requestsPage.BookRequests;
                vm.CurrentRequestPage = requestsPage.CurrentRequestPage;
                vm.TotalRequestPages = requestsPage.TotalRequestPages;

                if (requestsPage.TotalRequestPages > 0 && page > requestsPage.TotalRequestPages)
                    return RedirectToAction(nameof(Index), new { tab = "requests", page = requestsPage.TotalRequestPages });
            }
            else if (string.Equals(tab, "books", StringComparison.OrdinalIgnoreCase))
            {
                var booksPage = await _adminRepository.GetBooksPageAsync(page, 10);
                vm.Books = booksPage.Books;
                vm.CurrentPage = booksPage.CurrentPage;
                vm.TotalPages = booksPage.TotalPages;
                vm.TotalBookCount = booksPage.TotalBookCount;

                if (booksPage.TotalPages > 0 && page > booksPage.TotalPages)
                    return RedirectToAction(nameof(Index), new { tab = "books", page = booksPage.TotalPages });
            }

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> BookRequests(int page = 1)
        {
            ViewBag.ActiveTab = "requests";
            ViewData["Title"] = "Book Requests";

            var requestsPage = await _adminRepository.GetBookRequestsPageAsync(page, 10);

            if (requestsPage.TotalRequestPages > 0 && page > requestsPage.TotalRequestPages)
                return RedirectToAction(nameof(BookRequests), new { page = requestsPage.TotalRequestPages });

            return View(requestsPage);
        }

        [HttpGet]
        public async Task<IActionResult> Books(int page = 1)
        {
            ViewBag.ActiveTab = "books";
            ViewData["Title"] = "Book Management";

            var dashboard = await _adminRepository.GetBooksPageAsync(page, 10);

            if (dashboard.TotalPages > 0 && page > dashboard.TotalPages)
                return RedirectToAction(nameof(Books), new { page = dashboard.TotalPages });

            return View(dashboard);
        }

        [HttpGet]
        public async Task<IActionResult> Fines()
        {
            ViewBag.ActiveTab = "fines";
            ViewData["Title"] = "Fine Management";
            return View(await _adminRepository.GetDashboardAsync());
        }

        // ==========================================
        // STUDENT MANAGEMENT
        // ==========================================

        // Display all students

        [HttpGet]
        public async Task<IActionResult> StudentManagement()
        {
            ViewBag.ActiveTab = "students";

            var students = await _studentRepository.GetAllStudentsAsync();

            return View(students);
        }

        // Activate or deactivate student

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStudentStatus(int userID, bool isActive)
        {
            // Check which student was selected
            Console.WriteLine($"UserID: {userID}");
            Console.WriteLine($"New Status: {isActive}");

            if (userID <= 0)
            {
                TempData["ErrorMessage"] = "Invalid student ID.";
                return RedirectToAction(nameof(StudentManagement));
            }

            bool updated = await _studentRepository
                .UpdateStudentStatusAsync(userID, isActive);

            if (updated)
            {
                TempData["SuccessMessage"] =
                    $"Student #{userID} status updated to {(isActive ? "Active" : "Inactive")}.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    $"Failed to update student #{userID}.";
            }

            return RedirectToAction(nameof(StudentManagement));
        }

        // Existing separate deactivate action

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateStudent(int studentID)
        {
            bool updated = await _studentRepository
                .UpdateStudentStatusAsync(studentID, false);

            TempData[updated ? "SuccessMessage" : "ErrorMessage"] = updated
                ? "Student deactivated successfully."
                : "Student deactivation failed.";

            return RedirectToAction(nameof(StudentManagement));
        }

        // Existing separate activate action

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActivateStudent(int studentID)
        {
            bool updated = await _studentRepository
                .UpdateStudentStatusAsync(studentID, true);

            TempData[updated ? "SuccessMessage" : "ErrorMessage"] = updated
                ? "Student activated successfully."
                : "Student activation failed.";

            return RedirectToAction(nameof(StudentManagement));
        }

        // ==========================================
        // CREATE BOOK
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateBook(
            BookFormViewModel model,
            IFormFile? coverImage,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(model.Title) || model.TotalQuantity < 1)
            {
                TempData["ErrorMessage"] = "Enter a valid book title and quantity.";
                return RedirectToAction(nameof(Index), new { tab = "books" });
            }

            try
            {
                if (coverImage is { Length: > 0 })
                    model.CoverImageUrl = await SaveBookCoverImageAsync(coverImage, ct);

                await _adminRepository.CreateBookAsync(model);
                TempData["SuccessMessage"] = "Book added.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { tab = "books" });
        }

        // ==========================================
        // UPDATE BOOK
        // ==========================================

        [HttpPut]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateBook(
            BookFormViewModel model,
            IFormFile? coverImage,
            CancellationToken ct)
        {
            string redirectUrl = Url.Action(
                nameof(Index), new { tab = "books" })
                ?? "/Admin/Index?tab=books";

            if (model.BookId <= 0 ||
                string.IsNullOrWhiteSpace(model.Title) ||
                model.TotalQuantity < 0)
            {
                TempData["ErrorMessage"] = "Invalid book update data.";

                return BadRequest(new
                {
                    redirectUrl,
                    message = "Invalid book update data."
                });
            }

            try
            {
                if (coverImage is { Length: > 0 })
                    model.CoverImageUrl = await SaveBookCoverImageAsync(coverImage, ct);

                await _adminRepository.UpdateBookAsync(model);

                TempData["SuccessMessage"] = "Book updated.";

                return Ok(new { redirectUrl });
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;

                return BadRequest(new
                {
                    redirectUrl,
                    message = ex.Message
                });
            }
        }

        // ==========================================
        // SAVE BOOK COVER IMAGE
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveBookCoverImage(
            int bookId,
            IFormFile? coverImage,
            CancellationToken ct)
        {
            if (bookId <= 0 || coverImage == null || coverImage.Length == 0)
            {
                TempData["ErrorMessage"] =
                    "Please select a valid book cover image.";

                return RedirectToAction(nameof(Index), new { tab = "books" });
            }

            try
            {
                string imageUrl = await SaveBookCoverImageAsync(coverImage, ct);

                await _adminRepository.UpdateBookCoverImageAsync(bookId, imageUrl);

                TempData["SuccessMessage"] = "Book cover updated.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { tab = "books" });
        }

        // ==========================================
        // DELETE BOOK
        // ==========================================

        [HttpDelete]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteBook(int bookId)
        {
            string redirectUrl = Url.Action(
                nameof(Index), new { tab = "books" })
                ?? "/Admin/Index?tab=books";

            try
            {
                await _adminRepository.DeleteBookAsync(bookId);

                TempData["SuccessMessage"] = "Book deleted.";

                return Ok(new { redirectUrl });
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;

                return BadRequest(new
                {
                    redirectUrl,
                    message = ex.Message
                });
            }
        }

        // ==========================================
        // ISSUE BOOK
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IssueBook(IssueBookViewModel model)
        {
            if (model.BookId <= 0)
            {
                TempData["ErrorMessage"] =
                    "Select an available book to issue.";

                return RedirectToAction(nameof(Index), new { tab = "issues" });
            }

            if (model.StudentUserId <= 0)
            {
                TempData["ErrorMessage"] =
                    "Enter a valid numeric Student User ID.";

                return RedirectToAction(nameof(Index), new { tab = "issues" });
            }

            DateTime dueDate = model.DueDate == default
                ? DateTime.Today.AddDays(14)
                : model.DueDate;

            try
            {
                await _adminRepository.IssueBookAsync(
                    model.BookId, model.StudentUserId, dueDate);

                TempData["SuccessMessage"] =
                    $"Book issued to Student #{model.StudentUserId}.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { tab = "issues" });
        }

        // ==========================================
        // UPDATE DUE DATE
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateDueDate(
            int issueId, DateTime dueDate)
        {
            if (issueId <= 0)
            {
                TempData["ErrorMessage"] = "Invalid issue record.";

                return RedirectToAction(nameof(Index), new { tab = "issues" });
            }

            if (dueDate == default)
            {
                TempData["ErrorMessage"] = "Select a valid due date.";

                return RedirectToAction(nameof(Index), new { tab = "issues" });
            }

            try
            {
                await _adminRepository.UpdateIssueDueDateAsync(
                    issueId, dueDate.Date);

                TempData["SuccessMessage"] =
                    $"Due date updated to {dueDate:yyyy-MM-dd}.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { tab = "issues" });
        }

        // ==========================================
        // RETURN BOOK
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnBook(int issueId)
        {
            if (issueId <= 0)
            {
                TempData["ErrorMessage"] = "Invalid issue record.";

                return RedirectToAction(nameof(Index), new { tab = "issues" });
            }

            try
            {
                await _adminRepository.ReturnBookAsync(issueId);

                TempData["SuccessMessage"] = "Book returned.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { tab = "issues" });
        }

        // ==========================================
        // MARK FINE PAID
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkFinePaid(int fineId)
        {
            if (fineId <= 0)
            {
                TempData["ErrorMessage"] = "Invalid fine record.";

                return RedirectToAction(nameof(Index), new { tab = "fines" });
            }

            try
            {
                await _adminRepository.MarkFinePaidAsync(fineId);

                TempData["SuccessMessage"] = "Fine marked as paid.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index), new { tab = "fines" });
        }

        [HttpGet]
        public Task<IActionResult> Reports(ReportFilterViewModel filter, int page = 1) => Report("books", filter, page);

        [HttpGet]
        public Task<IActionResult> BookReports(ReportFilterViewModel filter, int page = 1) => Report("books", filter, page);

        [HttpGet]
        public Task<IActionResult> StudentReports(ReportFilterViewModel filter, int page = 1) => Report("students", filter, page);

        [HttpGet]
        public Task<IActionResult> IssueReports(ReportFilterViewModel filter, int page = 1) => Report("issues", filter, page);

        [HttpGet]
        public Task<IActionResult> FineReports(ReportFilterViewModel filter, int page = 1) => Report("fines", filter, page);

        [HttpGet]
        public Task<IActionResult> OverdueReports(ReportFilterViewModel filter, int page = 1) => Report("overdue", filter, page);

        [HttpGet]
        public Task<IActionResult> RequestReports(ReportFilterViewModel filter, int page = 1) => Report("requests", filter, page);

        private async Task<IActionResult> Report(string type, ReportFilterViewModel? filter = null, int page = 1)
        {
            filter ??= new ReportFilterViewModel();
            DateTime today = DateTime.Today;
            (filter.FromDate, filter.ToDate) = filter.Range?.ToLowerInvariant() switch
            {
                "today" => (today, today),
                "weekly" => (today.AddDays(-6), today),
                "monthly" => (new DateTime(today.Year, today.Month, 1), today),
                _ => (filter.FromDate, filter.ToDate)
            };

            var model = await _adminRepository.GetReportAsync(type, filter, page);
            model.Categories = await _adminRepository.GetReportCategoriesAsync();
            model.Title = type switch
            {
                "students" => "Student Activity Reports",
                "issues" => "Issue & Return Reports",
                "fines" => "Fine Collection Reports",
                "overdue" => "Overdue Reports",
                "requests" => "Book Request Reports",
                _ => "Book Inventory Reports"
            };
            model.Metrics = AddMetricLabels(type, model.Metrics);
            model.Chart = model.Rows
                .Select(row => row.Values.ToArray())
                .Where(values => values.Length > 1 && decimal.TryParse(values[1].Value, out _))
                .Take(8)
                .Select(values => new ReportChartItemViewModel
                {
                    Label = values[0].Value,
                    Value = decimal.Parse(values[1].Value)
                })
                .ToList();
            ViewBag.ActiveTab = "reports";
            string view = type switch { "students" => "StudentReports", "issues" => "IssueReports", "fines" => "FineReports", "overdue" => "OverdueReports", "requests" => "RequestReports", _ => "BookReports" };
            return View($"~/Views/Reports/{view}.cshtml", model);
        }

        [HttpGet]
        public async Task<IActionResult> ExportReport(string type = "books", ReportFilterViewModel? filter = null)
        {
            filter ??= new ReportFilterViewModel();
            var model = await _adminRepository.GetReportAsync(type, filter);
            var csv = new StringBuilder();
            if (model.Rows.Count > 0)
            {
                string[] headers = model.Rows[0].Values.Keys.ToArray();
                csv.AppendLine(string.Join(",", headers.Select(CsvValue)));
                foreach (var row in model.Rows)
                    csv.AppendLine(string.Join(",", headers.Select(h => CsvReportValue(h, row.Values.GetValueOrDefault(h)))));
            }
            return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"book-nest-{type}-report.csv");
        }

        private static List<ReportMetricViewModel> AddMetricLabels(string type, List<ReportMetricViewModel> metrics)
        {
            string[] labels = type switch
            {
                "students" => ["Total Students", "Active Students", "Inactive Students", "Active Borrowers"],
                "issues" => ["Issued Books", "Returned Books", "Currently Issued", "Late Returns"],
                "fines" => ["Total Fines", "Paid Fines", "Pending Fines", "Monthly Collection"],
                "overdue" => ["Overdue Books", "Students Affected", "Overdue Days", "Fine Amount"],
                "requests" => ["Total Requests", "Pending", "Approved", "Rejected/Returned"],
                _ => ["Total Books", "Available Books", "Issued Books", "Most Borrowed"]
            };
            for (int i = 0; i < metrics.Count && i < labels.Length; i++) metrics[i].Label = labels[i];
            return metrics;
        }

        private static string CsvValue(string? value) => $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";

        private static string CsvReportValue(string header, string? value)
        {
            if (header.Contains("Date", StringComparison.OrdinalIgnoreCase) &&
                DateTime.TryParse(value, out DateTime date))
            {
                value = date.ToString("yyyy-MM-dd");
            }

            return CsvValue(value);
        }

        // ==========================================
        // SAVE BOOK COVER IMAGE METHOD
        // ==========================================

        private async Task<string> SaveBookCoverImageAsync(
            IFormFile file,
            CancellationToken ct)
        {
            string ext = Path.GetExtension(file.FileName).ToLowerInvariant();

            string[] allowedExtensions =
                [".jpg", ".jpeg", ".png", ".webp"];

            if (!allowedExtensions.Contains(ext))
                throw new InvalidOperationException(
                    "Only JPG, JPEG, PNG, and WEBP images are allowed.");

            string webRoot = _environment.WebRootPath
                ?? Path.Combine(_environment.ContentRootPath, "wwwroot");

            string uploadsDir = Path.Combine(
                webRoot, "uploads", "books");

            Directory.CreateDirectory(uploadsDir);

            string fileName = $"{Guid.NewGuid():N}{ext}";

            string fullPath = Path.Combine(uploadsDir, fileName);

            await using var stream = new FileStream(
                fullPath, FileMode.Create);

            await file.CopyToAsync(stream, ct);

            return $"/uploads/books/{fileName}";
        }
    }
}
