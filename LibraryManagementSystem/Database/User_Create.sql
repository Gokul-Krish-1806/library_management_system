USE LibraryManagementDB;
GO

CREATE OR ALTER PROCEDURE dbo.User_Create
    @FirstName    VARCHAR(100),
    @LastName     VARCHAR(100),
    @DateOfBirth  DATE,
    @Gender       VARCHAR(20),
    @PhoneNumber  BIGINT,
    @Email        VARCHAR(256),
    @Address      VARCHAR(500),
    @State        VARCHAR(100),
    @City         VARCHAR(100),
    @Username     VARCHAR(100),
    @PasswordHash VARCHAR(500),
    @Role         VARCHAR(20),
    @IsActive     BIT
AS
BEGIN
    SET NOCOUNT ON;

    -- 1. Check duplicate phone number
    IF EXISTS
    (
        SELECT 1
        FROM dbo.Users
        WHERE PhoneNumber = @PhoneNumber
    )
    BEGIN
        SELECT
            0 AS UserId,
            'PHONE_EXISTS' AS ResultCode;
        RETURN;
    END;

    -- 2. Check duplicate username
    IF EXISTS
    (
        SELECT 1
        FROM dbo.Users
        WHERE Username = @Username
    )
    BEGIN
        SELECT
            0 AS UserId,
            'USERNAME_EXISTS' AS ResultCode;
        RETURN;
    END;

    -- 3. Check duplicate email
    IF EXISTS
    (
        SELECT 1
        FROM dbo.Users
        WHERE Email = @Email
    )
    BEGIN
        SELECT
            0 AS UserId,
            'EMAIL_EXISTS' AS ResultCode;
        RETURN;
    END;

    -- 4. Insert new user
    INSERT INTO dbo.Users
    (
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
    )
    VALUES
    (
        @FirstName,
        @LastName,
        @DateOfBirth,
        @Gender,
        @PhoneNumber,
        @Email,
        @Address,
        @State,
        @City,
        @Username,
        @PasswordHash,
        @Role,
        @IsActive
    );

    -- 5. Return inserted user ID
    SELECT
        CAST(SCOPE_IDENTITY() AS INT) AS UserId,
        'SUCCESS' AS ResultCode;
END;
GO