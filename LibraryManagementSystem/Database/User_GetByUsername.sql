USE LibraryManagementDB;
GO

CREATE OR ALTER PROCEDURE dbo.User_GetByUsername
    @Username VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        UserId,
        FirstName,
        LastName,
        DateOfBirth,
        Gender,
        PhoneNumber,
        Email,
        Address,
        State,
        City,
        Username,
        PasswordHash,
        Role,
        IsActive
    FROM dbo.Users
    WHERE Username = @Username;
END;
GO