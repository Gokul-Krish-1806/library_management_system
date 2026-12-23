USE LibraryManagementDB;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_UpdateIssueDueDate
    @IssueId INT,
    @DueDate DATE
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE dbo.BookIssues
    SET DueDate = @DueDate
    WHERE IssueId = @IssueId
      AND ReturnDate IS NULL;

    IF @@ROWCOUNT = 0
        THROW 50023, 'Active issue not found.', 1;
END;
GO
