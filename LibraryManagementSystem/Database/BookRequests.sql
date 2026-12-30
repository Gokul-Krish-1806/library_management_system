USE LibraryManagementDB;
GO

IF OBJECT_ID('dbo.BookRequests', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.BookRequests
    (
        RequestId INT IDENTITY(1,1) PRIMARY KEY,
        StudentUserId INT NOT NULL REFERENCES dbo.Users(UserId),
        BookId INT NOT NULL REFERENCES dbo.Books(BookId),
        RequestDate DATETIME2 NOT NULL DEFAULT GETDATE(),
        PreferredDueDate DATE NOT NULL,
        FinalDueDate DATE NULL,
        IssueDate DATE NULL,
        Status VARCHAR(20) NOT NULL DEFAULT 'Pending'
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_ReturnBookRequest
    @RequestId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @IssueId INT, @CopyId INT;
        SELECT TOP (1) @IssueId = i.IssueId, @CopyId = i.CopyId
        FROM dbo.BookRequests r
        INNER JOIN dbo.BookCopies c ON c.BookId = r.BookId
        INNER JOIN dbo.BookIssues i ON i.CopyId = c.CopyId
            AND i.StudentId = r.StudentUserId
            AND i.ReturnDate IS NULL
        WHERE r.RequestId = @RequestId AND r.Status = 'Approved'
        ORDER BY i.IssueDate DESC;

        IF @IssueId IS NULL THROW 50033, 'Active issued book was not found for this request.', 1;

        DELETE FROM dbo.Fines WHERE IssueId = @IssueId;
        UPDATE dbo.BookIssues SET ReturnDate = CAST(GETDATE() AS DATE), Status = 'Returned' WHERE IssueId = @IssueId;
        UPDATE dbo.BookCopies SET Status = 'Available' WHERE CopyId = @CopyId;
        UPDATE dbo.BookRequests SET Status = 'Returned' WHERE RequestId = @RequestId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

CREATE OR ALTER PROCEDURE dbo.Student_SubmitBookRequest
    @StudentUserId INT, @BookId INT, @PreferredDueDate DATE
AS
BEGIN
    SET NOCOUNT ON;
    IF @PreferredDueDate < CAST(GETDATE() AS DATE) THROW 50024, 'Preferred due date cannot be in the past.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE UserId = @StudentUserId AND Role = 'Student') THROW 50025, 'Student account not found.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.Books WHERE BookId = @BookId) THROW 50026, 'Book not found.', 1;
    IF EXISTS (SELECT 1 FROM dbo.BookRequests WHERE StudentUserId = @StudentUserId AND BookId = @BookId AND Status = 'Pending') THROW 50026, 'You already have a pending request for this book.', 1;
    INSERT dbo.BookRequests (StudentUserId, BookId, RequestDate, PreferredDueDate)
    VALUES (@StudentUserId, @BookId, GETDATE(), @PreferredDueDate);
END;
GO

CREATE OR ALTER PROCEDURE dbo.Student_GetBookRequests
    @StudentUserId INT,
    @Status VARCHAR(20) = NULL,
    @PageNumber INT = NULL,
    @PageSize INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Offset INT = CASE
        WHEN @PageNumber IS NULL OR @PageSize IS NULL THEN 0
        ELSE (@PageNumber - 1) * @PageSize
    END;
    DECLARE @FetchSize INT = ISNULL(@PageSize, 2147483647);

    SELECT r.RequestId, r.BookId, b.Title AS BookTitle, r.RequestDate, r.PreferredDueDate,
           r.FinalDueDate, r.IssueDate, i.ReturnDate, r.Status
    FROM dbo.BookRequests r
    INNER JOIN dbo.Books b ON b.BookId = r.BookId
    OUTER APPLY
    (
        SELECT TOP (1) bi.ReturnDate
        FROM dbo.BookIssues bi
        INNER JOIN dbo.BookCopies bc ON bc.CopyId = bi.CopyId
        WHERE bc.BookId = r.BookId
          AND bi.StudentId = r.StudentUserId
        ORDER BY CASE
                     WHEN r.IssueDate IS NOT NULL
                          AND CONVERT(date, bi.IssueDate) = CONVERT(date, r.IssueDate) THEN 0
                     ELSE 1
                 END,
                 bi.IssueId DESC
    ) i
    WHERE r.StudentUserId = @StudentUserId
      AND (@Status IS NULL OR r.Status = @Status)
    ORDER BY r.RequestDate DESC, r.RequestId DESC
    OFFSET @Offset ROWS FETCH NEXT @FetchSize ROWS ONLY;

    SELECT COUNT(*)
    FROM dbo.BookRequests
    WHERE StudentUserId = @StudentUserId
      AND (@Status IS NULL OR Status = @Status);
END;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_GetBookRequests
AS
BEGIN
    SET NOCOUNT ON;
    SELECT r.RequestId, r.BookId, b.Title AS BookTitle, r.StudentUserId,
           CONCAT(u.FirstName, ' ', u.LastName) AS StudentName, r.RequestDate,
           r.PreferredDueDate, r.FinalDueDate, r.IssueDate, i.ReturnDate, r.Status
    FROM dbo.BookRequests r
    INNER JOIN dbo.Books b ON b.BookId = r.BookId
    INNER JOIN dbo.Users u ON u.UserId = r.StudentUserId
    OUTER APPLY
    (
        SELECT TOP (1) bi.ReturnDate
        FROM dbo.BookIssues bi
        INNER JOIN dbo.BookCopies bc ON bc.CopyId = bi.CopyId
        WHERE bc.BookId = r.BookId
          AND bi.StudentId = r.StudentUserId
        ORDER BY CASE
                     WHEN r.IssueDate IS NOT NULL
                          AND CONVERT(date, bi.IssueDate) = CONVERT(date, r.IssueDate) THEN 0
                     ELSE 1
                 END,
                 bi.IssueId DESC
    ) i
    ORDER BY CASE WHEN r.Status = 'Pending' THEN 0 ELSE 1 END, r.RequestDate DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_ApproveBookRequest
    @RequestId INT, @DueDate DATE
AS
BEGIN
    SET NOCOUNT ON; SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRANSACTION;
        DECLARE @BookId INT, @StudentUserId INT, @CopyId INT;
        SELECT @BookId = BookId, @StudentUserId = StudentUserId FROM dbo.BookRequests WHERE RequestId = @RequestId AND Status = 'Pending';
        IF @BookId IS NULL THROW 50030, 'Pending request not found.', 1;
        SELECT TOP (1) @CopyId = CopyId FROM dbo.BookCopies WITH (UPDLOCK, READPAST) WHERE BookId = @BookId AND Status = 'Available';
        IF @CopyId IS NULL THROW 50031, 'No available copy remains for this book.', 1;
        IF @DueDate < CAST(GETDATE() AS DATE) THROW 50034, 'Due date cannot be earlier than today.', 1;
        INSERT dbo.BookIssues (CopyId, StudentId, IssueDate, DueDate) VALUES (@CopyId, @StudentUserId, CAST(GETDATE() AS DATE), @DueDate);
        UPDATE dbo.BookCopies SET Status = 'Issued' WHERE CopyId = @CopyId;
        UPDATE dbo.BookRequests SET Status = 'Approved', FinalDueDate = @DueDate, IssueDate = CAST(GETDATE() AS DATE) WHERE RequestId = @RequestId;
        COMMIT;
    END TRY
    BEGIN CATCH IF @@TRANCOUNT > 0 ROLLBACK; THROW; END CATCH
END;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_RejectBookRequest
    @RequestId INT, @DueDate DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.BookRequests SET Status = 'Rejected' WHERE RequestId = @RequestId AND Status = 'Pending';
    IF @@ROWCOUNT = 0 THROW 50032, 'Pending request not found.', 1;
END;
GO
