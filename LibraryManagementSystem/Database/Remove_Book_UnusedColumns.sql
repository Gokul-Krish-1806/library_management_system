USE [LibraryManagementDB];
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Books', N'U') IS NULL
    THROW 50001, 'Table dbo.Books does not exist.', 1;

DECLARE @Columns TABLE
(
    ColumnName sysname NOT NULL PRIMARY KEY
);

INSERT INTO @Columns (ColumnName)
SELECT v.ColumnName
FROM (VALUES
    (N'ISBN'),
    (N'Publisher'),
    (N'PublishedYear'),
    (N'Description')
) AS v(ColumnName)
WHERE COL_LENGTH(N'dbo.Books', v.ColumnName) IS NOT NULL;

DECLARE @ColumnName sysname;
DECLARE @ConstraintName sysname;
DECLARE @IndexName sysname;
DECLARE @Sql nvarchar(max);

DECLARE default_constraints CURSOR LOCAL FAST_FORWARD FOR
SELECT c.name, col.name
FROM sys.default_constraints AS c
INNER JOIN sys.columns AS col
    ON col.object_id = c.parent_object_id
   AND col.column_id = c.parent_column_id
INNER JOIN @Columns AS target_columns
    ON target_columns.ColumnName = col.name
WHERE c.parent_object_id = OBJECT_ID(N'dbo.Books');

OPEN default_constraints;
FETCH NEXT FROM default_constraints INTO @ConstraintName, @ColumnName;

WHILE @@FETCH_STATUS = 0
BEGIN
    SET @Sql = N'ALTER TABLE dbo.Books DROP CONSTRAINT ' + QUOTENAME(@ConstraintName) + N';';
    EXEC sys.sp_executesql @Sql;
    FETCH NEXT FROM default_constraints INTO @ConstraintName, @ColumnName;
END;

CLOSE default_constraints;
DEALLOCATE default_constraints;

DECLARE key_constraints CURSOR LOCAL FAST_FORWARD FOR
SELECT DISTINCT kc.name
FROM sys.key_constraints AS kc
INNER JOIN sys.index_columns AS ic
    ON ic.object_id = kc.parent_object_id
   AND ic.index_id = kc.unique_index_id
INNER JOIN sys.columns AS col
    ON col.object_id = ic.object_id
   AND col.column_id = ic.column_id
INNER JOIN @Columns AS target_columns
    ON target_columns.ColumnName = col.name
WHERE kc.parent_object_id = OBJECT_ID(N'dbo.Books')
  AND kc.type = 'UQ';

OPEN key_constraints;
FETCH NEXT FROM key_constraints INTO @ConstraintName;

WHILE @@FETCH_STATUS = 0
BEGIN
    SET @Sql = N'ALTER TABLE dbo.Books DROP CONSTRAINT ' + QUOTENAME(@ConstraintName) + N';';
    EXEC sys.sp_executesql @Sql;
    FETCH NEXT FROM key_constraints INTO @ConstraintName;
END;

CLOSE key_constraints;
DEALLOCATE key_constraints;

DECLARE related_indexes CURSOR LOCAL FAST_FORWARD FOR
SELECT DISTINCT i.name
FROM sys.indexes AS i
INNER JOIN sys.index_columns AS ic
    ON ic.object_id = i.object_id
   AND ic.index_id = i.index_id
INNER JOIN sys.columns AS col
    ON col.object_id = ic.object_id
   AND col.column_id = ic.column_id
INNER JOIN @Columns AS target_columns
    ON target_columns.ColumnName = col.name
WHERE i.object_id = OBJECT_ID(N'dbo.Books')
  AND i.name IS NOT NULL
  AND i.is_primary_key = 0
  AND i.is_unique_constraint = 0;

OPEN related_indexes;
FETCH NEXT FROM related_indexes INTO @IndexName;

WHILE @@FETCH_STATUS = 0
BEGIN
    SET @Sql = N'DROP INDEX ' + QUOTENAME(@IndexName) + N' ON dbo.Books;';
    EXEC sys.sp_executesql @Sql;
    FETCH NEXT FROM related_indexes INTO @IndexName;
END;

CLOSE related_indexes;
DEALLOCATE related_indexes;

DECLARE columns_to_remove CURSOR LOCAL FAST_FORWARD FOR
SELECT ColumnName
FROM @Columns;

OPEN columns_to_remove;
FETCH NEXT FROM columns_to_remove INTO @ColumnName;

WHILE @@FETCH_STATUS = 0
BEGIN
    SET @Sql = N'ALTER TABLE dbo.Books DROP COLUMN ' + QUOTENAME(@ColumnName) + N';';
    EXEC sys.sp_executesql @Sql;
    FETCH NEXT FROM columns_to_remove INTO @ColumnName;
END;

CLOSE columns_to_remove;
DEALLOCATE columns_to_remove;

COMMIT TRANSACTION;
GO
