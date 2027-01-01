USE [LibraryManagementDB];
GO

CREATE OR ALTER PROCEDURE dbo.Student_GetAccountProfile
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UserId, FirstName, LastName, DateOfBirth, Gender, PhoneNumber,
           Email, Address, State, City, Username, Role, IsActive
    FROM dbo.Users
    WHERE UserId = @UserId AND Role = 'Student';
END;
GO

CREATE OR ALTER PROCEDURE dbo.Student_UpdateAccountProfile
    @UserId INT,
    @FirstName VARCHAR(100),
    @LastName VARCHAR(100),
    @PhoneNumber BIGINT,
    @Email VARCHAR(256),
    @Address VARCHAR(500),
    @State VARCHAR(100),
    @City VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users
    SET FirstName = @FirstName, LastName = @LastName, PhoneNumber = @PhoneNumber,
        Email = @Email, Address = @Address, State = @State, City = @City
    WHERE UserId = @UserId AND Role = 'Student';
    SELECT @@ROWCOUNT;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Student_GetAccountActivity
    @StudentUserId INT
AS
BEGIN
    SET NOCOUNT ON;
    EXEC dbo.Fine_Refresh;

    SELECT
        (SELECT COUNT(*) FROM dbo.BookIssues WHERE StudentId = @StudentUserId AND ReturnDate IS NULL AND Status <> 'Returned') AS IssuedCount,
        (SELECT COUNT(*) FROM dbo.BookIssues WHERE StudentId = @StudentUserId AND (ReturnDate IS NOT NULL OR Status = 'Returned')) AS ReturnedCount,
        (SELECT COUNT(*) FROM dbo.BookIssues WHERE StudentId = @StudentUserId AND ReturnDate IS NULL AND (Status = 'Overdue' OR DueDate < CAST(GETDATE() AS DATE))) AS OverdueCount,
        COALESCE((SELECT SUM(f.Amount) FROM dbo.Fines f INNER JOIN dbo.BookIssues i ON i.IssueId = f.IssueId WHERE i.StudentId = @StudentUserId AND f.PaymentStatus <> 'Paid'), 0) AS PendingFine,
        (SELECT COUNT(*) FROM dbo.BookRequests WHERE StudentUserId = @StudentUserId) AS TotalRequestCount,
        (SELECT COUNT(*) FROM dbo.BookRequests WHERE StudentUserId = @StudentUserId AND Status = 'Pending') AS PendingRequestCount,
        (SELECT COUNT(*) FROM dbo.BookRequests WHERE StudentUserId = @StudentUserId AND Status = 'Approved') AS ApprovedRequestCount,
        (SELECT COUNT(*) FROM dbo.BookRequests WHERE StudentUserId = @StudentUserId AND Status = 'Rejected') AS RejectedRequestCount;

    SELECT i.IssueId, b.Title AS BookTitle, b.Author, i.IssueDate, i.DueDate,
           i.ReturnDate, i.Status
    FROM dbo.BookIssues i
    INNER JOIN dbo.BookCopies c ON c.CopyId = i.CopyId
    INNER JOIN dbo.Books b ON b.BookId = c.BookId
    WHERE i.StudentId = @StudentUserId
    ORDER BY i.IssueDate DESC, i.IssueId DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.User_GetById
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UserId, FirstName, LastName, DateOfBirth, Gender, PhoneNumber,
           Email, Address, State, City, Username, PasswordHash, Role, IsActive
    FROM dbo.Users
    WHERE UserId = @UserId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.User_UpdatePasswordHash
    @UserId INT,
    @PasswordHash VARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users SET PasswordHash = @PasswordHash WHERE UserId = @UserId;
END;
GO
