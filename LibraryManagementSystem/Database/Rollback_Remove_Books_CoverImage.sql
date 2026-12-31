USE [LibraryManagementDB];
GO

/*
    Rollback for removing dbo.Books.CoverImage.
    The original column contained only NULL values when removed.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.Books', N'CoverImage') IS NULL
    ALTER TABLE dbo.Books ADD CoverImage NVARCHAR(1000) NULL;

/* CoverImageUrl remains the active application column. */
COMMIT TRANSACTION;
GO
