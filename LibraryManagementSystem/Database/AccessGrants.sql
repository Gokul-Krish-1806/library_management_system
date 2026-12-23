USE LibraryManagementDB;
GO

IF OBJECT_ID('dbo.Admins', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Admins
    (
        AdminId      INT IDENTITY(1,1) PRIMARY KEY,
        FirstName    VARCHAR(100) NOT NULL,
        LastName     VARCHAR(100) NOT NULL,
        Email        VARCHAR(256) NOT NULL UNIQUE,
        Username     VARCHAR(100) NOT NULL UNIQUE,
        PasswordHash VARCHAR(500) NOT NULL,
        Role         VARCHAR(20)  NOT NULL DEFAULT 'Admin',
        IsActive     BIT          NOT NULL DEFAULT 1,
        CreatedAt    DATETIME2    NOT NULL DEFAULT SYSUTCDATETIME()
    );
END;
GO

IF OBJECT_ID('dbo.UserAccessGrants', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserAccessGrants
    (
        GrantId        INT IDENTITY(1,1) PRIMARY KEY,
        UserId         INT          NOT NULL REFERENCES dbo.Users(UserId),
        GrantedByAdmin INT          NOT NULL REFERENCES dbo.Admins(AdminId),
        AccessRole     VARCHAR(20)  NOT NULL,
        IsActive       BIT          NOT NULL DEFAULT 1,
        GrantedAt      DATETIME2    NOT NULL DEFAULT SYSUTCDATETIME(),
        RevokedAt      DATETIME2    NULL,
        CONSTRAINT UQ_User_AccessRole UNIQUE (UserId, AccessRole)
    );
END;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_GetByUsername
    @Username VARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        AdminId,
        FirstName,
        LastName,
        Email,
        Username,
        PasswordHash,
        Role,
        IsActive
    FROM dbo.Admins
    WHERE Username = @Username;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Admin_UpdatePasswordHash
    @AdminId      INT,
    @PasswordHash VARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Admins
    SET PasswordHash = @PasswordHash
    WHERE AdminId = @AdminId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.AccessGrant_Upsert
    @UserId         INT,
    @GrantedByAdmin INT,
    @AccessRole     VARCHAR(20),
    @IsActive       BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.UserAccessGrants WHERE UserId = @UserId AND AccessRole = @AccessRole)
    BEGIN
        UPDATE dbo.UserAccessGrants
        SET
            GrantedByAdmin = @GrantedByAdmin,
            IsActive       = @IsActive,
            GrantedAt      = CASE WHEN @IsActive = 1 THEN SYSUTCDATETIME() ELSE GrantedAt END,
            RevokedAt      = CASE WHEN @IsActive = 0 THEN SYSUTCDATETIME() ELSE NULL END
        WHERE UserId = @UserId AND AccessRole = @AccessRole;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.UserAccessGrants (UserId, GrantedByAdmin, AccessRole, IsActive)
        VALUES (@UserId, @GrantedByAdmin, @AccessRole, @IsActive);
    END;

    UPDATE dbo.Users
    SET
        IsActive = @IsActive,
        Role     = CASE WHEN @IsActive = 1 THEN @AccessRole ELSE Role END
    WHERE UserId = @UserId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.AccessGrant_HasActive
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CAST(
        CASE WHEN EXISTS
        (
            SELECT 1
            FROM dbo.UserAccessGrants
            WHERE UserId = @UserId AND IsActive = 1
        )
        THEN 1 ELSE 0 END
    AS BIT);
END;
GO