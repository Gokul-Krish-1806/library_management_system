using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using LibraryManagementPortal.Models;

namespace LibraryManagementPortal.ViewModels
{
    public class StudentPortalViewModel
    {
        public int StudentUserId { get; set; }
        public int IssuedCount { get; set; }
        public int ReservedCount { get; set; }
        public int ReturnedCount { get; set; }
        public int OverdueCount { get; set; }
        public decimal PendingFine { get; set; }
        public int PendingRequestCount { get; set; }
        public int ApprovedRequestCount { get; set; }
        public int RejectedRequestCount { get; set; }
        public ApplicationUser? Profile { get; set; }
        public List<StudentBorrowingHistoryViewModel> BorrowingHistory { get; set; } = new();

        public List<StudentCatalogBookViewModel> CatalogBooks { get; set; } = new();
        public List<StudentIssuedBookViewModel> IssuedBooks { get; set; } = new();
        public List<StudentReservationViewModel> Reservations { get; set; } = new();
        public List<BookRequestViewModel> BookRequests { get; set; } = new();
        public string? RequestStatusFilter { get; set; }
        public int CurrentRequestPage { get; set; } = 1;
        public int RequestPageSize { get; set; } = 10;
        public int TotalRequestCount { get; set; }
        public int TotalRequestPages => RequestPageSize > 0
            ? (int)Math.Ceiling(TotalRequestCount / (double)RequestPageSize)
            : 0;
    }

    public class StudentCatalogBookViewModel
    {
        public int BookId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string Category { get; set; } = "General";
        public string? CoverImageUrl { get; set; }
        public int AvailableCopies { get; set; }
        public int TotalCopies { get; set; }
    }

    public class StudentIssuedBookViewModel
    {
        public int IssueId { get; set; }
        public string BookTitle { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string? CoverImageUrl { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public string Status { get; set; } = "Active";
    }

    public class StudentReservationViewModel
    {
        public int ReservationId { get; set; }
        public string BookTitle { get; set; } = string.Empty;
        public DateTime ReservedDate { get; set; }
        public string Status { get; set; } = "Reserved";
    }

    public class StudentBorrowingHistoryViewModel
    {
        public int IssueId { get; set; }
        public string BookTitle { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public DateTime? ReturnDate { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class StudentProfileUpdateViewModel
    {
        [Required, StringLength(100)] public string FirstName { get; set; } = string.Empty;
        [Required, StringLength(100)] public string LastName { get; set; } = string.Empty;
        [Required, Phone, StringLength(20)] public string PhoneNumber { get; set; } = string.Empty;
        [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = string.Empty;
        [Required, StringLength(500)] public string Address { get; set; } = string.Empty;
        [Required, StringLength(100)] public string State { get; set; } = string.Empty;
        [Required, StringLength(100)] public string City { get; set; } = string.Empty;
    }

    public class ChangePasswordViewModel
    {
        [Required, DataType(DataType.Password)] public string CurrentPassword { get; set; } = string.Empty;
        [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)] public string NewPassword { get; set; } = string.Empty;
        [Required, Compare(nameof(NewPassword)), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = string.Empty;
    }

}