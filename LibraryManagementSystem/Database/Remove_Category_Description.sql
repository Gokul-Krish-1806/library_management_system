USE [LibraryManagementDB];
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
    THROW 50003, 'Table dbo.Categories does not exist.', 1;

IF COL_LENGTH(N'dbo.Categories', N'Description') IS NOT NULL
BEGIN
    DECLARE @ConstraintName sysname;
    DECLARE @IndexName sysname;
    DECLARE @Sql nvarchar(max);

    DECLARE default_constraints CURSOR LOCAL FAST_FORWARD FOR
    SELECT dc.name
    FROM sys.default_constraints AS dc
    INNER JOIN sys.columns AS col
        ON col.object_id = dc.parent_object_id
       AND col.column_id = dc.parent_column_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Categories')
      AND col.name = N'Description';

    OPEN default_constraints;
    FETCH NEXT FROM default_constraints INTO @ConstraintName;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @Sql = N'ALTER TABLE dbo.Categories DROP CONSTRAINT ' + QUOTENAME(@ConstraintName) + N';';
        EXEC sys.sp_executesql @Sql;
        FETCH NEXT FROM default_constraints INTO @ConstraintName;
    END;

    CLOSE default_constraints;
    DEALLOCATE default_constraints;

    DECLARE related_indexes CURSOR LOCAL FAST_FORWARD FOR
    SELECT DISTINCT i.name
    FROM sys.indexes AS i
    INNER JOIN sys.index_columns AS ic
        ON ic.object_id = i.object_id
       AND ic.index_id = i.index_id
    INNER JOIN sys.columns AS col
        ON col.object_id = ic.object_id
       AND col.column_id = ic.column_id
    WHERE i.object_id = OBJECT_ID(N'dbo.Categories')
      AND i.name IS NOT NULL
      AND i.is_primary_key = 0
      AND i.is_unique_constraint = 0
      AND col.name = N'Description';

    OPEN related_indexes;
    FETCH NEXT FROM related_indexes INTO @IndexName;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        SET @Sql = N'DROP INDEX ' + QUOTENAME(@IndexName) + N' ON dbo.Categories;';
        EXEC sys.sp_executesql @Sql;
        FETCH NEXT FROM related_indexes INTO @IndexName;
    END;

    CLOSE related_indexes;
    DEALLOCATE related_indexes;

    ALTER TABLE dbo.Categories DROP COLUMN [Description];
END;

COMMIT TRANSACTION;
GO
