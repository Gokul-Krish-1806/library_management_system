using System;
using System.Collections.Generic;

namespace LibraryManagementPortal.ViewModels
{
    public class CategoryViewModel
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class BookCatalogFilterViewModel
    {
        public string? Search { get; set; }
        public int? CategoryId { get; set; }
        public string? Availability { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class BookCatalogItemViewModel
    {
        public int BookId { get; set; }
        public string? Isbn { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string? Publisher { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int? PublishedYear { get; set; }
        public string? CoverImageUrl { get; set; }
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public int IssuedCopies { get; set; }
        public int DamagedCopies { get; set; }
        public int LostCopies { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }
    }

    public class BookCatalogPageViewModel
    {
        public BookCatalogFilterViewModel Filter { get; set; } = new();
        public List<BookCatalogItemViewModel> Books { get; set; } = new();
        public List<CategoryViewModel> Categories { get; set; } = new();
        public int TotalItems { get; set; }
        public int TotalPages { get; set; } = 1;
    }
}
