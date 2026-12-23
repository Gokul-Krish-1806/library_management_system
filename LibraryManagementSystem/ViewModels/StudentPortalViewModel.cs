using System;
using System.Collections.Generic;

namespace LibraryManagementPortal.ViewModels
{
    public class StudentPortalViewModel
    {
        public int StudentUserId { get; set; }
        public int IssuedCount { get; set; }
        public int ReservedCount { get; set; }
        public int OverdueCount { get; set; }
        public decimal PendingFine { get; set; }

        public List<StudentCatalogBookViewModel> CatalogBooks { get; set; } = new();
        public List<StudentIssuedBookViewModel> IssuedBooks { get; set; } = new();
        public List<StudentReservationViewModel> Reservations { get; set; } = new();
        public List<BookRequestViewModel> BookRequests { get; set; } = new();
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

}