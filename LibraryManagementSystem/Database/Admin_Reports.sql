USE LibraryManagementDB;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_ReportCategories
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CategoryName FROM dbo.Categories ORDER BY CategoryName;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_ReportBooks
    @FromDate DATE = NULL, @ToDate DATE = NULL,
    @Search NVARCHAR(200) = NULL, @Category NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        (SELECT COUNT(*) FROM dbo.BookCopies) AS Metric1,
        (SELECT COUNT(*) FROM dbo.BookCopies WHERE Status = 'Available') AS Metric2,
        (SELECT COUNT(*) FROM dbo.BookCopies WHERE Status = 'Issued') AS Metric3,
        ISNULL((SELECT TOP (1) COUNT(*) FROM dbo.BookIssues bi INNER JOIN dbo.BookCopies bc ON bc.CopyId = bi.CopyId INNER JOIN dbo.Books b ON b.BookId = bc.BookId GROUP BY b.BookId ORDER BY COUNT(*) DESC), 0) AS Metric4;
    SELECT c.CategoryName AS Category, COUNT(bc.CopyId) AS TotalBooks,
           SUM(CASE WHEN bc.Status = 'Available' THEN 1 ELSE 0 END) AS AvailableBooks,
           SUM(CASE WHEN bc.Status = 'Issued' THEN 1 ELSE 0 END) AS IssuedBooks
    FROM dbo.Categories c LEFT JOIN dbo.Books b ON b.CategoryId = c.CategoryId LEFT JOIN dbo.BookCopies bc ON bc.BookId = b.BookId
    WHERE (@Category IS NULL OR c.CategoryName = @Category) AND (@Search IS NULL OR b.Title LIKE '%' + @Search + '%' OR b.Author LIKE '%' + @Search + '%')
    GROUP BY c.CategoryName
    HAVING COUNT(bc.CopyId) > 0
    ORDER BY TotalBooks DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_ReportStudents
    @FromDate DATE = NULL, @ToDate DATE = NULL,
    @Search NVARCHAR(200) = NULL, @Category NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) AS Metric1, SUM(CASE WHEN IsActive = 1 THEN 1 ELSE 0 END) AS Metric2, SUM(CASE WHEN IsActive = 0 THEN 1 ELSE 0 END) AS Metric3,
           (SELECT COUNT(DISTINCT StudentId) FROM dbo.BookIssues WHERE (@FromDate IS NULL OR IssueDate >= @FromDate) AND (@ToDate IS NULL OR IssueDate < DATEADD(DAY,1,@ToDate))) AS Metric4
    FROM dbo.Users WHERE Role = 'Student';
    SELECT u.UserId AS StudentId, CONCAT(u.FirstName, ' ', u.LastName) AS StudentName, u.Email,
           CASE WHEN u.IsActive = 1 THEN 'Active' ELSE 'Inactive' END AS Status,
           COUNT(bi.IssueId) AS BorrowedBooks, MAX(bi.IssueDate) AS LastBorrowed
    FROM dbo.Users u LEFT JOIN dbo.BookIssues bi ON bi.StudentId = u.UserId AND (@FromDate IS NULL OR bi.IssueDate >= @FromDate) AND (@ToDate IS NULL OR bi.IssueDate < DATEADD(DAY,1,@ToDate))
    WHERE u.Role = 'Student' AND (@Search IS NULL OR CONCAT(u.FirstName, ' ', u.LastName) LIKE '%' + @Search + '%' OR u.Email LIKE '%' + @Search + '%')
    GROUP BY u.UserId, u.FirstName, u.LastName, u.Email, u.IsActive ORDER BY BorrowedBooks DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_ReportIssues
    @FromDate DATE = NULL, @ToDate DATE = NULL,
    @Search NVARCHAR(200) = NULL, @Category NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(CASE WHEN ReturnDate IS NULL THEN 1 END) AS Metric1, COUNT(CASE WHEN ReturnDate IS NOT NULL THEN 1 END) AS Metric2,
           COUNT(CASE WHEN ReturnDate IS NULL THEN 1 END) AS Metric3, COUNT(CASE WHEN ReturnDate IS NOT NULL AND ReturnDate > DueDate THEN 1 END) AS Metric4
    FROM dbo.BookIssues WHERE (@FromDate IS NULL OR IssueDate >= @FromDate) AND (@ToDate IS NULL OR IssueDate < DATEADD(DAY,1,@ToDate));
    SELECT bi.IssueId, b.Title AS BookTitle, CONCAT(u.FirstName, ' ', u.LastName) AS StudentName, bi.IssueDate, bi.DueDate, bi.ReturnDate,
           CASE WHEN bi.ReturnDate IS NULL AND bi.DueDate < CAST(GETDATE() AS DATE) THEN 'Overdue' ELSE bi.Status END AS Status
    FROM dbo.BookIssues bi INNER JOIN dbo.BookCopies bc ON bc.CopyId = bi.CopyId INNER JOIN dbo.Books b ON b.BookId = bc.BookId INNER JOIN dbo.Users u ON u.UserId = bi.StudentId
    WHERE (@FromDate IS NULL OR bi.IssueDate >= @FromDate) AND (@ToDate IS NULL OR bi.IssueDate < DATEADD(DAY,1,@ToDate)) AND (@Search IS NULL OR b.Title LIKE '%' + @Search + '%' OR CONCAT(u.FirstName, ' ', u.LastName) LIKE '%' + @Search + '%')
    ORDER BY bi.IssueDate DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_ReportFines
    @FromDate DATE = NULL, @ToDate DATE = NULL,
    @Search NVARCHAR(200) = NULL, @Category NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ISNULL(SUM(Amount),0) AS Metric1, ISNULL(SUM(CASE WHEN PaymentStatus = 'Paid' THEN Amount ELSE 0 END),0) AS Metric2,
           ISNULL(SUM(CASE WHEN PaymentStatus <> 'Paid' THEN Amount ELSE 0 END),0) AS Metric3,
           ISNULL(SUM(CASE WHEN PaymentStatus = 'Paid' AND PaidAt >= DATEFROMPARTS(YEAR(GETDATE()),MONTH(GETDATE()),1) THEN Amount ELSE 0 END),0) AS Metric4
    FROM dbo.Fines WHERE (@FromDate IS NULL OR CreatedAt >= @FromDate) AND (@ToDate IS NULL OR CreatedAt < DATEADD(DAY,1,@ToDate));
    SELECT f.FineId, CONCAT(u.FirstName, ' ', u.LastName) AS StudentName, b.Title AS BookTitle, f.Amount, f.PaymentStatus, f.CreatedAt, f.PaidAt
    FROM dbo.Fines f INNER JOIN dbo.BookIssues bi ON bi.IssueId = f.IssueId INNER JOIN dbo.BookCopies bc ON bc.CopyId = bi.CopyId INNER JOIN dbo.Books b ON b.BookId = bc.BookId INNER JOIN dbo.Users u ON u.UserId = bi.StudentId
    WHERE (@FromDate IS NULL OR f.CreatedAt >= @FromDate) AND (@ToDate IS NULL OR f.CreatedAt < DATEADD(DAY,1,@ToDate)) AND (@Search IS NULL OR b.Title LIKE '%' + @Search + '%' OR CONCAT(u.FirstName, ' ', u.LastName) LIKE '%' + @Search + '%') ORDER BY f.CreatedAt DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_ReportOverdue
    @FromDate DATE = NULL, @ToDate DATE = NULL,
    @Search NVARCHAR(200) = NULL, @Category NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.Fine_Refresh;
    SELECT COUNT(*) AS Metric1, COUNT(DISTINCT bi.StudentId) AS Metric2, ISNULL(SUM(DATEDIFF(DAY,bi.DueDate,CAST(GETDATE() AS DATE))),0) AS Metric3, ISNULL(SUM(f.Amount),0) AS Metric4
    FROM dbo.BookIssues bi LEFT JOIN dbo.Fines f ON f.IssueId = bi.IssueId WHERE bi.ReturnDate IS NULL AND bi.DueDate < CAST(GETDATE() AS DATE) AND (@Search IS NULL OR EXISTS (SELECT 1 FROM dbo.Users u WHERE u.UserId = bi.StudentId AND CONCAT(u.FirstName, ' ', u.LastName) LIKE '%' + @Search + '%'));
    SELECT b.Title AS BookTitle, CONCAT(u.FirstName, ' ', u.LastName) AS StudentName, u.Email, bi.DueDate, DATEDIFF(DAY,bi.DueDate,CAST(GETDATE() AS DATE)) AS OverdueDays, ISNULL(f.Amount,0) AS FineAmount
    FROM dbo.BookIssues bi INNER JOIN dbo.BookCopies bc ON bc.CopyId = bi.CopyId INNER JOIN dbo.Books b ON b.BookId = bc.BookId INNER JOIN dbo.Users u ON u.UserId = bi.StudentId LEFT JOIN dbo.Fines f ON f.IssueId = bi.IssueId
    WHERE bi.ReturnDate IS NULL AND bi.DueDate < CAST(GETDATE() AS DATE) AND (@Search IS NULL OR b.Title LIKE '%' + @Search + '%' OR CONCAT(u.FirstName, ' ', u.LastName) LIKE '%' + @Search + '%') ORDER BY OverdueDays DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_ReportRequests
    @FromDate DATE = NULL, @ToDate DATE = NULL,
    @Search NVARCHAR(200) = NULL, @Category NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) AS Metric1, SUM(CASE WHEN Status='Pending' THEN 1 ELSE 0 END) AS Metric2, SUM(CASE WHEN Status='Approved' THEN 1 ELSE 0 END) AS Metric3, SUM(CASE WHEN Status IN ('Rejected','Returned') THEN 1 ELSE 0 END) AS Metric4 FROM dbo.BookRequests WHERE (@FromDate IS NULL OR RequestDate >= @FromDate) AND (@ToDate IS NULL OR RequestDate < DATEADD(DAY,1,@ToDate));
    SELECT r.RequestId, b.Title AS BookTitle, CONCAT(u.FirstName, ' ', u.LastName) AS StudentName, r.RequestDate, r.Status, r.PreferredDueDate, r.FinalDueDate, r.IssueDate
    FROM dbo.BookRequests r INNER JOIN dbo.Books b ON b.BookId = r.BookId INNER JOIN dbo.Users u ON u.UserId = r.StudentUserId
    WHERE (@FromDate IS NULL OR r.RequestDate >= @FromDate) AND (@ToDate IS NULL OR r.RequestDate < DATEADD(DAY,1,@ToDate)) AND (@Search IS NULL OR b.Title LIKE '%' + @Search + '%' OR CONCAT(u.FirstName, ' ', u.LastName) LIKE '%' + @Search + '%') ORDER BY r.RequestDate DESC;
END;
GO
