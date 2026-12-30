USE LibraryManagementDB;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.BookIssues')
      AND name = N'IX_BookIssues_ActiveDueDate'
)
BEGIN
    CREATE INDEX IX_BookIssues_ActiveDueDate
        ON dbo.BookIssues (ReturnDate, DueDate)
        INCLUDE (IssueId, Status, StudentId, CopyId);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Fines')
      AND name = N'IX_Fines_PaymentStatusPaidAt'
)
BEGIN
    CREATE INDEX IX_Fines_PaymentStatusPaidAt
        ON dbo.Fines (PaymentStatus, PaidAt)
        INCLUDE (IssueId, Amount);
END;
GO

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Fines')
      AND name = N'UX_Fines_IssueId'
)
BEGIN
    CREATE UNIQUE INDEX UX_Fines_IssueId ON dbo.Fines (IssueId);
END;
GO

CREATE OR ALTER PROCEDURE dbo.Fine_Refresh
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today DATE = CAST(GETDATE() AS DATE);
    DECLARE @DailyRate DECIMAL(10, 2) = 5.00;

    UPDATE dbo.BookIssues
    SET Status = N'Overdue'
    WHERE ReturnDate IS NULL
      AND Status <> N'Returned'
      AND DueDate < @Today;

    INSERT INTO dbo.Fines (IssueId, Amount, PaymentStatus, CreatedAt)
    SELECT
        bi.IssueId,
        CAST(DATEDIFF(DAY, bi.DueDate, @Today) AS DECIMAL(10, 2)) * @DailyRate,
        N'Pending',
        SYSUTCDATETIME()
    FROM dbo.BookIssues AS bi
    WHERE bi.ReturnDate IS NULL
      AND bi.Status <> N'Returned'
      AND bi.DueDate < @Today
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.Fines AS f
          WHERE f.IssueId = bi.IssueId
      );

    UPDATE f
    SET f.Amount = CAST(DATEDIFF(DAY, bi.DueDate, @Today) AS DECIMAL(10, 2)) * @DailyRate
    FROM dbo.Fines AS f
    INNER JOIN dbo.BookIssues AS bi
        ON bi.IssueId = f.IssueId
    WHERE f.PaymentStatus <> N'Paid'
      AND bi.ReturnDate IS NULL
      AND bi.Status <> N'Returned'
      AND bi.DueDate < @Today;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_MarkFinePaid
    @FineId INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Fines
    SET PaymentStatus = N'Paid',
        PaidAt = SYSUTCDATETIME()
    WHERE FineId = @FineId
      AND PaymentStatus <> N'Paid';
END;
GO

CREATE OR ALTER PROCEDURE dbo.Student_GetPortalData
    @StudentUserId INT
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.Fine_Refresh;

    SELECT
        (
            SELECT COUNT(*)
            FROM dbo.BookIssues AS bi
            WHERE bi.StudentId = @StudentUserId
              AND bi.ReturnDate IS NULL
              AND bi.Status <> N'Returned'
        ) AS IssuedCount,
        (
            SELECT COUNT(*)
            FROM dbo.Reservations AS r
            WHERE r.StudentId = @StudentUserId
        ) AS ReservedCount,
        (
            SELECT COUNT(*)
            FROM dbo.BookIssues AS bi
            WHERE bi.StudentId = @StudentUserId
              AND bi.ReturnDate IS NULL
              AND bi.Status <> N'Returned'
              AND (bi.Status = N'Overdue' OR bi.DueDate < CAST(GETDATE() AS DATE))
        ) AS OverdueCount,
        COALESCE
        (
            (
                SELECT SUM(f.Amount)
                FROM dbo.Fines AS f
                INNER JOIN dbo.BookIssues AS bi ON bi.IssueId = f.IssueId
                WHERE bi.StudentId = @StudentUserId
                  AND f.PaymentStatus <> N'Paid'
            ),
            0
        ) AS PendingFine;

    ;WITH ActiveIssuedCopies AS
    (
        SELECT DISTINCT bi.CopyId
        FROM dbo.BookIssues AS bi
        WHERE bi.ReturnDate IS NULL
          AND bi.Status <> N'Returned'
    )
    SELECT
        b.BookId,
        b.Title,
        b.Author,
        CAST(b.CategoryId AS NVARCHAR(50)) AS Category,
        COALESCE(NULLIF(b.CoverImageUrl, N''), b.CoverImage) AS CoverImageUrl,
        COUNT(bc.CopyId) AS TotalCopies,
        SUM(CASE
            WHEN bc.CopyId IS NULL THEN 0
            WHEN aic.CopyId IS NULL THEN 1
            ELSE 0
        END) AS AvailableCopies
    FROM dbo.Books AS b
    LEFT JOIN dbo.BookCopies AS bc ON bc.BookId = b.BookId
    LEFT JOIN ActiveIssuedCopies AS aic ON aic.CopyId = bc.CopyId
    GROUP BY b.BookId, b.Title, b.Author, b.CategoryId, b.CoverImageUrl, b.CoverImage;

    SELECT
        bi.IssueId,
        b.Title AS BookTitle,
        b.Author,
        COALESCE(NULLIF(b.CoverImageUrl, N''), b.CoverImage) AS CoverImageUrl,
        bi.IssueDate,
        bi.DueDate,
        bi.ReturnDate,
        CASE WHEN bi.DueDate < CAST(GETDATE() AS DATE) THEN N'Overdue' ELSE bi.Status END AS Status
    FROM dbo.BookIssues AS bi
    INNER JOIN dbo.BookCopies AS bc ON bc.CopyId = bi.CopyId
    INNER JOIN dbo.Books AS b ON b.BookId = bc.BookId
    WHERE bi.StudentId = @StudentUserId
      AND bi.ReturnDate IS NULL
      AND bi.Status <> N'Returned'
    ORDER BY bi.DueDate ASC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_GetDashboardData
AS
BEGIN
    SET NOCOUNT ON;

    EXEC dbo.Fine_Refresh;

    SELECT
        ISNULL((SELECT COUNT(*) FROM dbo.BookCopies), 0) AS TotalBooks,
        ISNULL((SELECT COUNT(*) FROM dbo.Users WHERE Role = 'Student'), 0) AS TotalStudents,
        ISNULL((SELECT COUNT(*) FROM dbo.BookIssues WHERE ReturnDate IS NULL), 0) AS IssuedBooks,
        ISNULL((SELECT COUNT(*) FROM dbo.BookIssues WHERE ReturnDate IS NULL AND DueDate < CAST(GETDATE() AS DATE)), 0) AS OverdueBooks,
        ISNULL((SELECT SUM(Amount) FROM dbo.Fines WHERE PaymentStatus <> 'Paid'), 0) AS PendingFines,
        ISNULL((SELECT SUM(Amount) FROM dbo.Fines WHERE PaymentStatus = 'Paid' AND PaidAt >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)), 0) AS MonthlyFineCollected;

    SELECT
        b.BookId, b.Title, b.Author, b.CoverImageUrl,
        ISNULL(c.CategoryName, '') AS Category,
        COUNT(bc.CopyId) AS TotalQuantity,
        SUM(CASE WHEN bc.Status = 'Available' THEN 1 ELSE 0 END) AS AvailableQuantity
    FROM dbo.Books b
    LEFT JOIN dbo.Categories c ON c.CategoryId = b.CategoryId
    LEFT JOIN dbo.BookCopies bc ON bc.BookId = b.BookId
    GROUP BY b.BookId, b.Title, b.Author, b.CoverImageUrl, c.CategoryName
    ORDER BY b.Title;

    SELECT
        bi.IssueId,
        bc.BookId,
        b.Title AS BookTitle,
        u.UserId AS StudentUserId,
        (u.FirstName + ' ' + u.LastName) AS StudentName,
        bi.IssueDate,
        bi.DueDate,
        bi.ReturnDate,
        CASE WHEN bi.DueDate < CAST(GETDATE() AS DATE) THEN 'Overdue' ELSE bi.Status END AS Status
    FROM dbo.BookIssues bi
    INNER JOIN dbo.BookCopies bc ON bc.CopyId = bi.CopyId
    INNER JOIN dbo.Books b ON b.BookId = bc.BookId
    INNER JOIN dbo.Users u ON u.UserId = bi.StudentId
    WHERE bi.ReturnDate IS NULL
    ORDER BY bi.IssueDate DESC;

    SELECT
        f.FineId,
        f.IssueId,
        u.UserId AS StudentUserId,
        (u.FirstName + ' ' + u.LastName) AS StudentName,
        b.Title AS BookTitle,
        f.Amount,
        CASE WHEN f.PaymentStatus = 'Paid' THEN f.Amount ELSE 0 END AS PaidAmount,
        bi.DueDate,
        CASE WHEN f.PaymentStatus = 'Paid' THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS IsPaid,
        f.PaidAt,
        CASE
            WHEN f.PaymentStatus = 'Paid' THEN N'Fine paid'
            ELSE N'Payment pending'
        END AS TransactionDetails
    FROM dbo.Fines f
    INNER JOIN dbo.BookIssues bi ON bi.IssueId = f.IssueId
    INNER JOIN dbo.BookCopies bc ON bc.CopyId = bi.CopyId
    INNER JOIN dbo.Books b ON b.BookId = bc.BookId
    INNER JOIN dbo.Users u ON u.UserId = bi.StudentId
    ORDER BY f.FineId DESC;
END;
GO
