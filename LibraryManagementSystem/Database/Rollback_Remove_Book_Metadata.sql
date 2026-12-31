USE [LibraryManagementDB];
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Books', N'ISBN') IS NULL
    ALTER TABLE dbo.Books ADD ISBN NVARCHAR(60) NULL;
IF COL_LENGTH(N'dbo.Books', N'Publisher') IS NULL
    ALTER TABLE dbo.Books ADD Publisher NVARCHAR(300) NULL;
IF COL_LENGTH(N'dbo.Books', N'Description') IS NULL
    ALTER TABLE dbo.Books ADD Description NVARCHAR(2000) NULL;
IF COL_LENGTH(N'dbo.Books', N'PublishedYear') IS NULL
    ALTER TABLE dbo.Books ADD PublishedYear INT NULL;

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Books')
      AND name = N'UX_Books_ISBN'
)
    CREATE UNIQUE INDEX [UX_Books_ISBN]
        ON dbo.Books (ISBN)
        WHERE ISBN IS NOT NULL;

COMMIT TRANSACTION;
GO
