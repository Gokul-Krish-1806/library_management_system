USE [LibraryManagementDB];
GO

IF COL_LENGTH(N'dbo.BookRequests', N'AdminRemarks') IS NOT NULL
    ALTER TABLE [dbo].[BookRequests] DROP COLUMN [AdminRemarks];
GO

IF COL_LENGTH(N'dbo.BookRequests', N'ApprovedDate') IS NOT NULL
    ALTER TABLE [dbo].[BookRequests] DROP COLUMN [ApprovedDate];
GO
