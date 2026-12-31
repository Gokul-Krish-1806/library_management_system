using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LibraryManagementPortal.Models;
using LibraryManagementPortal.ViewModels;

namespace LibraryManagementPortal.Interfaces
{
    public interface IAdminRepository
    {
        Task<AdminAccount?> GetAdminByUsernameAsync(string username);
        Task UpdateAdminPasswordHashAsync(int adminId, string passwordHash);

        Task<AdminDashboardViewModel> GetDashboardAsync();
        Task<AdminDashboardViewModel> GetBookRequestsPageAsync(int page, int pageSize);
        Task<AdminDashboardViewModel> GetBooksPageAsync(int page, int pageSize);
        Task<List<BookItemViewModel>> GetBooksAsync();
        Task<BookFormViewModel?> GetBookByIdAsync(int bookId);
        Task CreateBookAsync(BookFormViewModel model);
        Task UpdateBookAsync(BookFormViewModel model);
        Task UpdateBookCoverImageAsync(int bookId, string coverImageUrl);
        Task DeleteBookAsync(int bookId);

        Task IssueBookAsync(int bookId, int studentUserId, DateTime dueDate);
        Task UpdateIssueDueDateAsync(int issueId, DateTime dueDate);
        Task ReturnBookAsync(int issueId);
        Task MarkFinePaidAsync(int fineId);
        Task ApproveBookRequestAsync(int requestId, DateTime dueDate, string? remarks);
        Task RejectBookRequestAsync(int requestId, string? remarks);
        Task ReturnBookRequestAsync(int requestId);
        Task<ReportViewModel> GetReportAsync(string reportType, ReportFilterViewModel filter, int page = 1, int pageSize = ReportViewModel.DefaultPageSize);
        Task<List<string>> GetReportCategoriesAsync();
    }
}