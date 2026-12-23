using System;

namespace LibraryManagementPortal.ViewModels
{
    public class FineItemViewModel
    {
        public int FineId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string BookTitle { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public bool IsPaid { get; set; }
        public DateTime? PaidDate { get; set; }
    }
}