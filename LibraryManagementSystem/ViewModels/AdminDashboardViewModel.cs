using System;
using System.Collections.Generic;

namespace LibraryManagementPortal.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalBooks { get; set; }
        public int TotalStudents { get; set; }
        public int IssuedBooks { get; set; }
        public int OverdueBooks { get; set; }
        public decimal PendingFines { get; set; }
        public decimal MonthlyFineCollected { get; set; }

        public List<BookItemViewModel> Books { get; set; } = new();
        public List<IssueRecordViewModel> ActiveIssues { get; set; } = new();
        public List<FineReportViewModel> Fines { get; set; } = new();
        public List<BookRequestViewModel> BookRequests { get; set; } = new();
        public int CurrentPage { get; set; }
        public int TotalPages { get; set; }
        public int TotalBookCount { get; set; }
        public int CurrentRequestPage { get; set; }
        public int TotalRequestPages { get; set; }
    }

    public class BookRequestViewModel
    {
        public int RequestId { get; set; }
        public int BookId { get; set; }
        public string BookTitle { get; set; } = string.Empty;
        public int StudentUserId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public DateTime RequestDate { get; set; }
        public DateTime PreferredDueDate { get; set; }
        public DateTime? FinalDueDate { get; set; }
        public DateTime? IssueDate { get; set; }
        public DateTime? ReturnDate { get; set; }
        public string Status { get; set; } = "Pending";
        public string? AdminRemarks { get; set; }
    }

    public class BookItemViewModel
    {
        public int BookId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? CoverImageUrl { get; set; }
        public int TotalQuantity { get; set; }
        public int AvailableQuantity { get; set; }
    }

    public class BookFormViewModel
    {
        public int BookId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? CoverImageUrl { get; set; }
        public int TotalQuantity { get; set; } = 1;
    }

    public class IssueBookViewModel
    {
        public int BookId { get; set; }
        public int StudentUserId { get; set; }
        public DateTime DueDate { get; set; } = DateTime.Today.AddDays(14);
    }

    public class IssueRecordViewModel
    {
        public int IssueId { get; set; }
        public int BookId { get; set; }
        public string BookTitle { get; set; } = string.Empty;
        public int StudentUserId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? ReturnDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class FineReportViewModel
    {
        public int FineId { get; set; }
        public int IssueId { get; set; }
        public int StudentUserId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string BookTitle { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public decimal PaidAmount { get; set; }
        public bool IsPaid { get; set; }
        public DateTime? DueDate { get; set; }
        public DateTime? PaidDate { get; set; }
        public string? TransactionDetails { get; set; }
    }
}