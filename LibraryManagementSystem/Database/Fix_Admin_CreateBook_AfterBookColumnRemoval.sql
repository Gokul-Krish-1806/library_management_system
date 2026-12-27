USE [LibraryManagementDB];
GO

CREATE OR ALTER PROCEDURE dbo.Admin_CreateBook
    @Title NVARCHAR(200),
    @Author NVARCHAR(150),
    @Category NVARCHAR(100),
    @TotalQuantity INT,
    @CoverImageUrl NVARCHAR(300) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @CleanCategory NVARCHAR(100) =
            CASE WHEN NULLIF(LTRIM(RTRIM(@Category)), '') IS NULL THEN N'General' ELSE LTRIM(RTRIM(@Category)) END;

        DECLARE @CategoryId INT = (
            SELECT TOP (1) CategoryId
            FROM dbo.Categories
            WHERE CategoryName = @CleanCategory
        );

        IF @CategoryId IS NULL
        BEGIN
            INSERT INTO dbo.Categories (CategoryName)
            VALUES (@CleanCategory);
            SET @CategoryId = CAST(SCOPE_IDENTITY() AS INT);
        END;

        INSERT INTO dbo.Books (Title, Author, CategoryId, CoverImageUrl)
        VALUES (
            LTRIM(RTRIM(@Title)),
            LTRIM(RTRIM(@Author)),
            @CategoryId,
            NULLIF(LTRIM(RTRIM(@CoverImageUrl)), N'')
        );

        DECLARE @BookId INT = CAST(SCOPE_IDENTITY() AS INT);
        DECLARE @TargetCopies INT = CASE WHEN @TotalQuantity < 0 THEN 0 ELSE @TotalQuantity END;
        DECLARE @i INT = 1;

        WHILE @i <= @TargetCopies
        BEGIN
            DECLARE @Barcode NVARCHAR(50) =
                CONCAT(N'BC-', @BookId, N'-', RIGHT(CONCAT(N'0000', @i), 4), N'-', LEFT(REPLACE(CAST(NEWID() AS NVARCHAR(36)), '-', ''), 4));

            INSERT INTO dbo.BookCopies (BookId, Barcode, Status)
            VALUES (@BookId, UPPER(@Barcode), N'Available');

            SET @i += 1;
        END;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO
