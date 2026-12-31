USE [LibraryManagementDB];
GO

/*
    PROPOSAL ONLY - NOT EXECUTED.
    This script applies only the non-destructive, verified index/FK changes.
    It intentionally stops if orphaned BookRequests exist.
*/
SET XACT_ABORT ON;
SET NOCOUNT ON;

BEGIN TRANSACTION;

IF EXISTS
(
    SELECT 1
    FROM dbo.BookRequests AS r
    LEFT JOIN dbo.Users AS u ON u.UserId = r.StudentUserId
    WHERE u.UserId IS NULL
)
    THROW 51001, 'Cannot add BookRequests -> Users FK: orphaned student references exist.', 1;

IF EXISTS
(
    SELECT 1
    FROM dbo.BookRequests AS r
    LEFT JOIN dbo.Books AS b ON b.BookId = r.BookId
    WHERE b.BookId IS NULL
)
    THROW 51002, 'Cannot add BookRequests -> Books FK: orphaned book references exist. Restore or archive these rows first.', 1;

/* Remove only exact duplicate non-constraint unique indexes. */
IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Categories') AND name = N'UX_Categories_CategoryName')
    DROP INDEX [UX_Categories_CategoryName] ON dbo.Categories;

IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Fines') AND name = N'UX_Fines_IssueId')
    DROP INDEX [UX_Fines_IssueId] ON dbo.Fines;

/* Supporting indexes for existing joins and filters. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.BookRequests') AND name = N'IX_BookRequests_BookId')
    CREATE INDEX [IX_BookRequests_BookId]
        ON dbo.BookRequests (BookId)
        INCLUDE (StudentUserId, Status, RequestDate);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Books') AND name = N'IX_Books_CategoryId')
    CREATE INDEX [IX_Books_CategoryId]
        ON dbo.Books (CategoryId)
        INCLUDE (Title, Author, CoverImageUrl);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.BookIssues') AND name = N'IX_BookIssues_CopyId')
    CREATE INDEX [IX_BookIssues_CopyId]
        ON dbo.BookIssues (CopyId)
        INCLUDE (StudentId, IssueDate, ReturnDate, Status);

/* Add missing relationships only after the preflight checks pass. */
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BookRequests_Users')
    ALTER TABLE dbo.BookRequests WITH CHECK
        ADD CONSTRAINT [FK_BookRequests_Users]
        FOREIGN KEY (StudentUserId) REFERENCES dbo.Users(UserId);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_BookRequests_Books')
    ALTER TABLE dbo.BookRequests WITH CHECK
        ADD CONSTRAINT [FK_BookRequests_Books]
        FOREIGN KEY (BookId) REFERENCES dbo.Books(BookId);

COMMIT TRANSACTION;
GO

/* Deliberately deferred until application/procedure updates are approved:
   - Users.State/City -> Users.CityId using dbo.States/dbo.Cities
   - VARCHAR conversions for status/code columns
   - removal of legacy/unused columns
   - removal of legacy stored procedures
*/
