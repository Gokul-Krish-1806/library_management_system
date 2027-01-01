using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using LibraryManagementPortal.Data;
using LibraryManagementPortal.Interfaces;
using LibraryManagementPortal.Models;
using LibraryManagementPortal.ViewModels;

namespace LibraryManagementPortal.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly DbConnection _dbConnection;
        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher<ApplicationUser> _passwordHasher;

        public StudentController(DbConnection dbConnection, IUserRepository userRepository, IPasswordHasher<ApplicationUser> passwordHasher)
        {
            _dbConnection = dbConnection;
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Index()
        {
            return View(await LoadStudentPageAsync());
        }

        [HttpGet]
        public async Task<IActionResult> Account()
        {
            StudentPortalViewModel model = await LoadStudentPageAsync();
            model.Profile = await _userRepository.GetByIdAsync(GetCurrentUserId());
            (StudentPortalViewModel activity, List<StudentBorrowingHistoryViewModel> history) = await _userRepository.GetAccountActivityAsync(GetCurrentUserId());
            model.IssuedCount = activity.IssuedCount;
            model.ReturnedCount = activity.ReturnedCount;
            model.OverdueCount = activity.OverdueCount;
            model.PendingFine = activity.PendingFine;
            model.TotalRequestCount = activity.TotalRequestCount;
            model.PendingRequestCount = activity.PendingRequestCount;
            model.ApprovedRequestCount = activity.ApprovedRequestCount;
            model.RejectedRequestCount = activity.RejectedRequestCount;
            model.BorrowingHistory = history;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(StudentProfileUpdateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please correct the profile details and try again.";
                return RedirectToAction(nameof(Account));
            }

            bool updated = await _userRepository.UpdateProfileAsync(GetCurrentUserId(), new ApplicationUser
            {
                FirstName = model.FirstName, LastName = model.LastName, PhoneNumber = model.PhoneNumber,
                Email = model.Email, Address = model.Address, State = model.State, City = model.City
            });
            TempData[updated ? "SuccessMessage" : "ErrorMessage"] = updated ? "Profile updated successfully." : "Profile could not be updated.";
            return RedirectToAction(nameof(Account));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Enter a valid new password and confirmation.";
                return RedirectToAction(nameof(Account));
            }

            ApplicationUser? user = await _userRepository.GetByIdAsync(GetCurrentUserId());
            if (user == null || _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.CurrentPassword) == PasswordVerificationResult.Failed)
            {
                TempData["ErrorMessage"] = "The current password is incorrect.";
                return RedirectToAction(nameof(Account));
            }

            await _userRepository.UpdatePasswordHashAsync(user.UserId, _passwordHasher.HashPassword(user, model.NewPassword));
            TempData["SuccessMessage"] = "Password changed successfully.";
            return RedirectToAction(nameof(Account));
        }

        [HttpGet]
        public async Task<IActionResult> DownloadBorrowingHistory()
        {
            (_, List<StudentBorrowingHistoryViewModel> history) = await _userRepository.GetAccountActivityAsync(GetCurrentUserId());
            var csv = new System.Text.StringBuilder("Book,Author,Issued date,Due date,Returned date,Status\r\n");
            foreach (StudentBorrowingHistoryViewModel item in history)
                csv.AppendLine(string.Join(',', new[] { item.BookTitle, item.Author, item.IssueDate.ToString("yyyy-MM-dd"), item.DueDate.ToString("yyyy-MM-dd"), item.ReturnDate?.ToString("yyyy-MM-dd") ?? "", item.Status }.Select(EscapeCsv)));
            return File(System.Text.Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", "book-nest-borrowing-history.csv");
        }

        [HttpGet]
        public async Task<IActionResult> DownloadStudentIdCard()
        {
            ApplicationUser? user = await _userRepository.GetByIdAsync(GetCurrentUserId());
            if (user == null) return NotFound();
            string text = $"BOOK NEST LIBRARY\r\nStudent ID: {user.UserId}\r\nName: {user.FirstName} {user.LastName}\r\nEmail: {user.Email}\r\nStatus: {(user.IsActive ? "Active" : "Inactive")}\r\n";
            return File(System.Text.Encoding.UTF8.GetBytes(text), "text/plain", $"book-nest-student-id-{user.UserId}.txt");
        }

        private static string EscapeCsv(string value) => $"\"{value.Replace("\"", "\"\"")}\"";

        [HttpGet]
        public async Task<IActionResult> BorrowBooks()
        {
            return View(await LoadStudentPageAsync());
        }

        [HttpGet]
        public async Task<IActionResult> RequestStatus(string? status, int page = 1, int pageSize = 10)
        {
            string[] validStatuses = { "Pending", "Approved", "Rejected", "Returned" };
            string? selectedStatus = validStatuses.FirstOrDefault(validStatus =>
                string.Equals(validStatus, status, StringComparison.OrdinalIgnoreCase));

            int[] validPageSizes = { 10, 25, 50 };
            pageSize = validPageSizes.Contains(pageSize) ? pageSize : 10;
            page = Math.Max(page, 1);

            ViewBag.SelectedRequestStatus = selectedStatus;
            return View(await LoadStudentPageAsync(selectedStatus, page, pageSize));
        }

        private async Task<StudentPortalViewModel> LoadStudentPageAsync(string? requestStatus = null, int requestPage = 1, int requestPageSize = 10)
        {
            Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
            Response.Headers["Pragma"] = "no-cache";
            Response.Headers["Expires"] = "0";

            StudentPortalViewModel viewModel = await LoadPortalAsync(GetCurrentUserId(), requestStatus, requestPage, requestPageSize);
            ViewBag.HasStudentAlert = viewModel.OverdueCount > 0 || viewModel.PendingFine > 0m;
            return viewModel;
        }

        private int GetCurrentUserId()
        {
            string? claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(claim, out int id) ? id : 0;
        }

        private async Task<StudentPortalViewModel> LoadPortalAsync(int studentId, string? requestStatus = null, int requestPage = 1, int requestPageSize = 10)
        {
            var vm = new StudentPortalViewModel
            {
                StudentUserId = studentId,
                RequestStatusFilter = requestStatus,
                CurrentRequestPage = requestPage,
                RequestPageSize = requestStatus == null ? 10 : requestPageSize
            };

            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            await using SqlCommand cmd = new SqlCommand("dbo.Student_GetPortalData", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@StudentUserId", SqlDbType.Int).Value = studentId;

            await using SqlDataReader r = await cmd.ExecuteReaderAsync();

            if (await r.ReadAsync())
            {
                int issuedOrd = GetOrdinalSafe(r, "IssuedCount");
                int reservedOrd = GetOrdinalSafe(r, "ReservedCount");
                int overdueOrd = GetOrdinalSafe(r, "OverdueCount");
                int fineOrd = GetOrdinalSafe(r, "PendingFine");

                vm.IssuedCount = issuedOrd >= 0 && !r.IsDBNull(issuedOrd) ? Convert.ToInt32(r.GetValue(issuedOrd)) : 0;
                vm.ReservedCount = reservedOrd >= 0 && !r.IsDBNull(reservedOrd) ? Convert.ToInt32(r.GetValue(reservedOrd)) : 0;
                vm.OverdueCount = overdueOrd >= 0 && !r.IsDBNull(overdueOrd) ? Convert.ToInt32(r.GetValue(overdueOrd)) : 0;
                vm.PendingFine = fineOrd >= 0 && !r.IsDBNull(fineOrd) ? Math.Round(Convert.ToDecimal(r.GetValue(fineOrd)), 2) : 0m;
            }

            if (await r.NextResultAsync())
            {
                int bookIdOrd = GetOrdinalSafe(r, "BookId");
                int titleOrd = GetOrdinalSafe(r, "Title");
                int authorOrd = GetOrdinalSafe(r, "Author");
                int categoryOrd = FirstExistingOrdinal(r, "Category", "CategoryName");
                int coverOrd = FirstExistingOrdinal(r, "CoverImageUrl", "CoverImage");
                int totalOrd = FirstExistingOrdinal(r, "TotalCopies", "TotalQuantity");
                int availOrd = FirstExistingOrdinal(r, "AvailableCopies", "AvailableQuantity");

                while (await r.ReadAsync())
                {
                    vm.CatalogBooks.Add(new StudentCatalogBookViewModel
                    {
                        BookId = bookIdOrd >= 0 && !r.IsDBNull(bookIdOrd) ? Convert.ToInt32(r.GetValue(bookIdOrd)) : 0,
                        Title = titleOrd >= 0 && !r.IsDBNull(titleOrd) ? r.GetValue(titleOrd).ToString() ?? "" : "",
                        Author = authorOrd >= 0 && !r.IsDBNull(authorOrd) ? r.GetValue(authorOrd).ToString() ?? "" : "",
                        Category = categoryOrd >= 0 && !r.IsDBNull(categoryOrd) ? r.GetValue(categoryOrd).ToString() ?? "General" : "General",
                        CoverImageUrl = coverOrd >= 0 && !r.IsDBNull(coverOrd) ? r.GetValue(coverOrd).ToString() : null,
                        TotalCopies = totalOrd >= 0 && !r.IsDBNull(totalOrd) ? Convert.ToInt32(r.GetValue(totalOrd)) : 0,
                        AvailableCopies = availOrd >= 0 && !r.IsDBNull(availOrd) ? Convert.ToInt32(r.GetValue(availOrd)) : 0
                    });
                }
            }

            if (await r.NextResultAsync())
            {
                int issueIdOrd = GetOrdinalSafe(r, "IssueId");
                int titleOrd = FirstExistingOrdinal(r, "BookTitle", "Title");
                int authorOrd = GetOrdinalSafe(r, "Author");
                int coverOrd = FirstExistingOrdinal(r, "CoverImageUrl", "CoverImage");
                int issueDateOrd = GetOrdinalSafe(r, "IssueDate");
                int dueDateOrd = GetOrdinalSafe(r, "DueDate");
                int returnDateOrd = GetOrdinalSafe(r, "ReturnDate");
                int statusOrd = GetOrdinalSafe(r, "Status");

                while (await r.ReadAsync())
                {
                    string status = statusOrd >= 0 && !r.IsDBNull(statusOrd) ? r.GetValue(statusOrd).ToString() ?? "Issued" : "Issued";
                    bool hasBeenReturned = returnDateOrd >= 0 && !r.IsDBNull(returnDateOrd);

                    if (hasBeenReturned || string.Equals(status, "Returned", StringComparison.OrdinalIgnoreCase))
                        continue;

                    vm.IssuedBooks.Add(new StudentIssuedBookViewModel
                    {
                        IssueId = issueIdOrd >= 0 && !r.IsDBNull(issueIdOrd) ? Convert.ToInt32(r.GetValue(issueIdOrd)) : 0,
                        BookTitle = titleOrd >= 0 && !r.IsDBNull(titleOrd) ? r.GetValue(titleOrd).ToString() ?? "" : "",
                        Author = authorOrd >= 0 && !r.IsDBNull(authorOrd) ? r.GetValue(authorOrd).ToString() ?? "" : "",
                        CoverImageUrl = coverOrd >= 0 && !r.IsDBNull(coverOrd) ? r.GetValue(coverOrd).ToString() : null,
                        IssueDate = issueDateOrd >= 0 && !r.IsDBNull(issueDateOrd) ? Convert.ToDateTime(r.GetValue(issueDateOrd)) : DateTime.Today,
                        DueDate = dueDateOrd >= 0 && !r.IsDBNull(dueDateOrd) ? Convert.ToDateTime(r.GetValue(dueDateOrd)) : DateTime.Today,
                        Status = status
                    });
                }

                vm.IssuedCount = vm.IssuedBooks.Count;
                vm.OverdueCount = vm.IssuedBooks.Count(b =>
                    string.Equals(b.Status, "Overdue", StringComparison.OrdinalIgnoreCase) ||
                    b.DueDate.Date < DateTime.Today);
            }

            (List<BookRequestViewModel> requests, int totalCount) = await LoadRequestsAsync(studentId, requestStatus, requestPage, requestPageSize);
            vm.BookRequests.AddRange(requests);
            vm.TotalRequestCount = totalCount;
            return vm;
        }

        private async Task<(List<BookRequestViewModel> Requests, int TotalCount)> LoadRequestsAsync(int studentId, string? status, int page, int pageSize)
        {
            var requests = new List<BookRequestViewModel>();
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();
            await using SqlCommand cmd = new SqlCommand("dbo.Student_GetBookRequests", conn) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@StudentUserId", SqlDbType.Int).Value = studentId;
            cmd.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value = (object?)status ?? DBNull.Value;
            cmd.Parameters.Add("@PageNumber", SqlDbType.Int).Value = status == null ? DBNull.Value : page;
            cmd.Parameters.Add("@PageSize", SqlDbType.Int).Value = status == null ? DBNull.Value : pageSize;

            await using SqlDataReader r = await cmd.ExecuteReaderAsync();
            int returnDateOrd = GetOrdinalSafe(r, "ReturnDate");
            while (await r.ReadAsync())
            {
                requests.Add(new BookRequestViewModel
                {
                    RequestId = Convert.ToInt32(r["RequestId"]),
                    BookId = Convert.ToInt32(r["BookId"]),
                    BookTitle = r["BookTitle"].ToString() ?? "",
                    RequestDate = Convert.ToDateTime(r["RequestDate"]),
                    PreferredDueDate = Convert.ToDateTime(r["PreferredDueDate"]),
                    FinalDueDate = r["FinalDueDate"] == DBNull.Value ? null : Convert.ToDateTime(r["FinalDueDate"]),
                    IssueDate = r["IssueDate"] == DBNull.Value ? null : Convert.ToDateTime(r["IssueDate"]),
                    ReturnDate = returnDateOrd >= 0 && !r.IsDBNull(returnDateOrd) ? Convert.ToDateTime(r.GetValue(returnDateOrd)) : null,
                    Status = r["Status"].ToString() ?? "Pending"
                });
            }

            int totalCount = 0;
            if (await r.NextResultAsync() && await r.ReadAsync() && !r.IsDBNull(0))
                totalCount = Convert.ToInt32(r.GetValue(0));

            return (requests, totalCount);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestBook(int bookId, DateTime preferredDueDate)
        {
            if (bookId <= 0 || preferredDueDate.Date < DateTime.Today)
            {
                TempData["ErrorMessage"] = "Select a valid preferred due date.";
                return RedirectToAction(nameof(BorrowBooks));
            }

            try
            {
                await _userRepository.SubmitBookRequestAsync(GetCurrentUserId(), bookId, preferredDueDate);
                TempData["SuccessMessage"] = "Book request submitted for admin approval.";
            }
            catch (InvalidOperationException ex) { TempData["ErrorMessage"] = ex.Message; }
            return RedirectToAction(nameof(BorrowBooks));
        }

        private static int GetOrdinalSafe(IDataRecord record, string columnName)
        {
            for (int i = 0; i < record.FieldCount; i++)
            {
                if (string.Equals(record.GetName(i), columnName, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        private static int FirstExistingOrdinal(IDataRecord record, params string[] names)
        {
            foreach (string name in names)
            {
                int ordinal = GetOrdinalSafe(record, name);
                if (ordinal >= 0)
                    return ordinal;
            }
            return -1;
        }
    }
}