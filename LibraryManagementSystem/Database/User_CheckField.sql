USE LibraryManagementDB;
GO

CREATE OR ALTER PROCEDURE dbo.User_CheckField
    @FieldName  VARCHAR(50),
    @FieldValue VARCHAR(500)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ColumnName VARCHAR(50) =
        CASE @FieldName
            WHEN 'FirstName'   THEN 'FirstName'
            WHEN 'LastName'    THEN 'LastName'
            WHEN 'PhoneNumber' THEN 'PhoneNumber'
            WHEN 'Email'       THEN 'Email'
            WHEN 'Address'     THEN 'Address'
            WHEN 'Username'    THEN 'Username'
            ELSE NULL
        END;

    IF @ColumnName IS NULL
    BEGIN
        SELECT CAST(0 AS BIT) AS ExistsValue;
        RETURN;
    END;

    IF @ColumnName = 'PhoneNumber'
    BEGIN
        IF TRY_CAST(@FieldValue AS BIGINT) IS NULL
        BEGIN
            SELECT CAST(0 AS BIT) AS ExistsValue;
            RETURN;
        END;

        SELECT CAST(
            CASE WHEN EXISTS
            (
                SELECT 1
                FROM dbo.Users
                WHERE PhoneNumber = TRY_CAST(@FieldValue AS BIGINT)
            )
            THEN 1 ELSE 0 END
        AS BIT) AS ExistsValue;
        RETURN;
    END;

    DECLARE @Sql NVARCHAR(MAX) = N'
        SELECT CAST(
            CASE WHEN EXISTS
            (
                SELECT 1
                FROM dbo.Users
                WHERE ' + QUOTENAME(@ColumnName) + N' = @FieldValue
            )
            THEN 1 ELSE 0 END
        AS BIT) AS ExistsValue;';

    EXEC sys.sp_executesql
        @Sql,
        N'@FieldValue VARCHAR(500)',
        @FieldValue = @FieldValue;
END;
GO