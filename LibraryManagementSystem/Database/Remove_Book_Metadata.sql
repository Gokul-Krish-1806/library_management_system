USE [LibraryManagementDB];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_BookList
    @Search NVARCHAR(200) = NULL,
    @CategoryId INT = NULL,
    @Availability NVARCHAR(20) = NULL,
    @IncludeDeleted BIT = 0,
    @Page INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    SET @Page = CASE WHEN @Page < 1 THEN 1 ELSE @Page END;
    SET @PageSize = CASE WHEN @PageSize BETWEEN 1 AND 100 THEN @PageSize ELSE 10 END;

    ;WITH BookData AS
    (
        SELECT b.BookId, b.Title, b.Author, b.CategoryId, c.CategoryName,
               b.CoverImageUrl, b.IsDeleted, b.DeletedAt,
               COUNT(bc.CopyId) AS TotalCopies,
               SUM(CASE WHEN bc.Status = 'Available' THEN 1 ELSE 0 END) AS AvailableCopies,
               SUM(CASE WHEN bc.Status = 'Issued' THEN 1 ELSE 0 END) AS IssuedCopies,
               SUM(CASE WHEN LOWER(bc.Status) IN ('damaged', 'lost') THEN 1 ELSE 0 END) AS DamagedOrLostCopies,
               SUM(CASE WHEN LOWER(bc.Status) = 'damaged' THEN 1 ELSE 0 END) AS DamagedCopies,
               SUM(CASE WHEN LOWER(bc.Status) = 'lost' THEN 1 ELSE 0 END) AS LostCopies
        FROM dbo.Books AS b
        LEFT JOIN dbo.Categories AS c ON c.CategoryId = b.CategoryId
        LEFT JOIN dbo.BookCopies AS bc ON bc.BookId = b.BookId
        WHERE b.IsDeleted = @IncludeDeleted
          AND (@CategoryId IS NULL OR b.CategoryId = @CategoryId)
          AND (@Search IS NULL OR b.Title LIKE '%' + @Search + '%' OR b.Author LIKE '%' + @Search + '%')
        GROUP BY b.BookId, b.Title, b.Author, b.CategoryId, c.CategoryName,
                 b.CoverImageUrl, b.IsDeleted, b.DeletedAt
    )
    SELECT *, COUNT(*) OVER() AS TotalItems
    FROM BookData
    WHERE @Availability IS NULL
       OR (@Availability = 'available' AND AvailableCopies > 0)
       OR (@Availability = 'unavailable' AND AvailableCopies = 0)
    ORDER BY Title
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO

IF EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Books')
      AND name = N'UX_Books_ISBN'
)
    DROP INDEX [UX_Books_ISBN] ON dbo.Books;

ALTER TABLE dbo.Books
    DROP COLUMN ISBN, Publisher, Description, PublishedYear;

COMMIT TRANSACTION;
GO
