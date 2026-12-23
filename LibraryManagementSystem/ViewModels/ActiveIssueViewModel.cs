using System;

namespace LibraryManagementPortal.ViewModels
{
    public class ActiveIssueViewModel
    {
        public int IssueId { get; set; }
        public string BookTitle { get; set; } = string.Empty;
        public int StudentUserId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public string Status { get; set; } = "Issued";
    }
}