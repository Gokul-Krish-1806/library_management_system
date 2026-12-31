USE [LibraryManagementDB];
GO

/*
    Rollback for the proposed non-destructive index/FK changes.
    Run only if the corresponding proposal script was applied.
*/
SET XACT_ABORT ON;
SET NOCOUNT ON;

BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BookRequests_Books')
    ALTER TABLE dbo.BookRequests DROP CONSTRAINT [FK_BookRequests_Books];

IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BookRequests_Users')
    ALTER TABLE dbo.BookRequests DROP CONSTRAINT [FK_BookRequests_Users];

IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.BookIssues') AND name = N'IX_BookIssues_CopyId')
    DROP INDEX [IX_BookIssues_CopyId] ON dbo.BookIssues;

IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Books') AND name = N'IX_Books_CategoryId')
    DROP INDEX [IX_Books_CategoryId] ON dbo.Books;

IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.BookRequests') AND name = N'IX_BookRequests_BookId')
    DROP INDEX [IX_BookRequests_BookId] ON dbo.BookRequests;

/* Restore the duplicate indexes only when they do not already exist. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Categories') AND name = N'UX_Categories_CategoryName')
    CREATE UNIQUE INDEX [UX_Categories_CategoryName]
        ON dbo.Categories (CategoryName);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Fines') AND name = N'UX_Fines_IssueId')
    CREATE UNIQUE INDEX [UX_Fines_IssueId]
        ON dbo.Fines (IssueId);

COMMIT TRANSACTION;
GO
