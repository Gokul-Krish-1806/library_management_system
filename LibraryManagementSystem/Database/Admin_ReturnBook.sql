USE LibraryManagementDB;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_ReturnBook
    @IssueId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @CopyId INT;

        SELECT @CopyId = CopyId
        FROM dbo.BookIssues
        WHERE IssueId = @IssueId
          AND ReturnDate IS NULL;

        IF @CopyId IS NULL
            THROW 50022, 'Active issue not found.', 1;

        DELETE FROM dbo.Fines
        WHERE IssueId = @IssueId;

        DELETE FROM dbo.BookIssues
        WHERE IssueId = @IssueId
          AND ReturnDate IS NULL;

        IF @@ROWCOUNT = 0
            THROW 50022, 'Active issue not found.', 1;

        UPDATE dbo.BookCopies
        SET Status = 'Available'
        WHERE CopyId = @CopyId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO
