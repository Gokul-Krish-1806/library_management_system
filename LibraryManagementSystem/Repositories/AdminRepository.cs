using System;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using LibraryManagementPortal.Data;
using LibraryManagementPortal.Interfaces;
using LibraryManagementPortal.Models;
using LibraryManagementPortal.ViewModels;

namespace LibraryManagementPortal.Repositories
{
    public class AdminRepository : IAdminRepository
    {
        private readonly DbConnection _dbConnection;

        public AdminRepository(DbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        public async Task<List<string>> GetReportCategoriesAsync()
        {
            var categories = new List<string>();
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();
            await using SqlCommand cmd = new("dbo.Admin_ReportCategories", conn) { CommandType = CommandType.StoredProcedure };
            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                categories.Add(reader["CategoryName"].ToString() ?? string.Empty);
            return categories;
        }

        public async Task<ReportViewModel> GetReportAsync(string reportType, ReportFilterViewModel filter, int page = 1, int pageSize = ReportViewModel.DefaultPageSize)
        {
            page = Math.Max(1, page);
            pageSize = Math.Max(1, pageSize);
            var report = new ReportViewModel { ReportType = reportType, Filter = filter, CurrentPage = page, PageSize = pageSize };
            string procedure = reportType switch
            {
                "students" => "dbo.Admin_ReportStudents",
                "issues" => "dbo.Admin_ReportIssues",
                "fines" => "dbo.Admin_ReportFines",
                "overdue" => "dbo.Admin_ReportOverdue",
                "requests" => "dbo.Admin_ReportRequests",
                _ => "dbo.Admin_ReportBooks"
            };

            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();
            await using SqlCommand cmd = new(procedure, conn) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@FromDate", SqlDbType.Date).Value = (object?)filter.FromDate?.Date ?? DBNull.Value;
            cmd.Parameters.Add("@ToDate", SqlDbType.Date).Value = (object?)filter.ToDate?.Date ?? DBNull.Value;
            cmd.Parameters.Add("@Search", SqlDbType.NVarChar, 200).Value = (object?)filter.Search?.Trim() ?? DBNull.Value;
            cmd.Parameters.Add("@Category", SqlDbType.NVarChar, 100).Value = (object?)filter.Category?.Trim() ?? DBNull.Value;

            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    string name = reader.GetName(i);
                    if (name.StartsWith("Metric", StringComparison.OrdinalIgnoreCase))
                        report.Metrics.Add(new ReportMetricViewModel { Value = reader.IsDBNull(i) ? 0 : Convert.ToDecimal(reader.GetValue(i)) });
                }
            }

            if (await reader.NextResultAsync())
            {
                while (await reader.ReadAsync())
                {
                    var row = new ReportRowViewModel();
                    for (int i = 0; i < reader.FieldCount; i++)
                        row.Values[reader.GetName(i)] = reader.IsDBNull(i) ? string.Empty : Convert.ToString(reader.GetValue(i)) ?? string.Empty;
                    report.Rows.Add(row);
                }
            }

            report.TotalRecords = report.Rows.Count;
            int totalPages = Math.Max(1, (int)Math.Ceiling(report.TotalRecords / (double)pageSize));
            page = Math.Min(page, totalPages);
            report.CurrentPage = page;
            report.Rows = report.Rows
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return report;
        }

        public async Task ReturnBookRequestAsync(int requestId)
        {
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            await using SqlCommand cmd = new SqlCommand("dbo.Admin_ReturnBookRequest", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@RequestId", SqlDbType.Int).Value = requestId;

            try
            {
                await cmd.ExecuteNonQueryAsync();
            }
            catch (SqlException ex) when (ex.Number == 50033)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }
        }

        public async Task<AdminAccount?> GetAdminByUsernameAsync(string username)
        {
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            await using SqlCommand cmd = new SqlCommand("dbo.Admin_GetByUsername", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@Username", SqlDbType.VarChar, 100).Value = username;

            await using SqlDataReader r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync()) return null;

            return new AdminAccount
            {
                AdminId = Convert.ToInt32(r["AdminId"]),
                FirstName = r["FirstName"].ToString() ?? "",
                LastName = r["LastName"].ToString() ?? "",
                Email = r["Email"].ToString() ?? "",
                Username = r["Username"].ToString() ?? "",
                PasswordHash = r["PasswordHash"].ToString() ?? "",
                Role = r["Role"].ToString() ?? "Admin",
                IsActive = Convert.ToBoolean(r["IsActive"])
            };
        }

        public async Task UpdateAdminPasswordHashAsync(int adminId, string passwordHash)
        {
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            await using SqlCommand cmd = new SqlCommand("dbo.Admin_UpdatePasswordHash", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId;
            cmd.Parameters.Add("@PasswordHash", SqlDbType.VarChar, 500).Value = passwordHash;

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<AdminDashboardViewModel> GetDashboardAsync()
        {
            var vm = new AdminDashboardViewModel();

            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            await using SqlCommand cmd = new SqlCommand("dbo.Admin_GetDashboardData", conn)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 120
            };

            await using SqlDataReader r = await cmd.ExecuteReaderAsync();

            if (await r.ReadAsync())
            {
                vm.TotalBooks = Convert.ToInt32(r["TotalBooks"]);
                vm.TotalStudents = Convert.ToInt32(r["TotalStudents"]);
                vm.IssuedBooks = Convert.ToInt32(r["IssuedBooks"]);
                vm.OverdueBooks = Convert.ToInt32(r["OverdueBooks"]);
                vm.PendingFines = Convert.ToDecimal(r["PendingFines"]);
                vm.MonthlyFineCollected = Convert.ToDecimal(r["MonthlyFineCollected"]);
            }

            if (await r.NextResultAsync())
            {
                while (await r.ReadAsync())
                    vm.Books.Add(MapBookItem(r));
            }

            if (await r.NextResultAsync())
            {
                while (await r.ReadAsync())
                {
                    vm.ActiveIssues.Add(new IssueRecordViewModel
                    {
                        IssueId = Convert.ToInt32(r["IssueId"]),
                        BookId = Convert.ToInt32(r["BookId"]),
                        BookTitle = r["BookTitle"].ToString() ?? "",
                        StudentUserId = Convert.ToInt32(r["StudentUserId"]),
                        StudentName = r["StudentName"].ToString() ?? "",
                        IssueDate = Convert.ToDateTime(r["IssueDate"]),
                        DueDate = Convert.ToDateTime(r["DueDate"]),
                        ReturnDate = r["ReturnDate"] == DBNull.Value ? null : Convert.ToDateTime(r["ReturnDate"]),
                        Status = r["Status"].ToString() ?? "Issued"
                    });
                }
            }

            if (await r.NextResultAsync())
            {
                int studentIdOrdinal = GetOptionalOrdinal(r, "StudentUserId", "StudentId", "UserId");
                int paidAmountOrdinal = GetOptionalOrdinal(r, "PaidAmount", "AmountPaid");
                int dueDateOrdinal = GetOptionalOrdinal(r, "DueDate");
                int transactionDetailsOrdinal = GetOptionalOrdinal(r, "TransactionDetails", "Remarks", "PaymentReference");

                while (await r.ReadAsync())
                {
                    vm.Fines.Add(new FineReportViewModel
                    {
                        FineId = Convert.ToInt32(r["FineId"]),
                        IssueId = Convert.ToInt32(r["IssueId"]),
                        StudentUserId = studentIdOrdinal < 0 || r.IsDBNull(studentIdOrdinal) ? 0 : Convert.ToInt32(r.GetValue(studentIdOrdinal)),
                        StudentName = r["StudentName"].ToString() ?? "",
                        BookTitle = r["BookTitle"].ToString() ?? "",
                        Amount = Convert.ToDecimal(r["Amount"]),
                        IsPaid = Convert.ToBoolean(r["IsPaid"]),
                        PaidAmount = paidAmountOrdinal < 0 || r.IsDBNull(paidAmountOrdinal) ? (Convert.ToBoolean(r["IsPaid"]) ? Convert.ToDecimal(r["Amount"]) : 0m) : Convert.ToDecimal(r.GetValue(paidAmountOrdinal)),
                        DueDate = dueDateOrdinal < 0 || r.IsDBNull(dueDateOrdinal) ? null : Convert.ToDateTime(r.GetValue(dueDateOrdinal)),
                        PaidDate = r["PaidAt"] == DBNull.Value ? null : Convert.ToDateTime(r["PaidAt"]),
                        TransactionDetails = transactionDetailsOrdinal < 0 || r.IsDBNull(transactionDetailsOrdinal) ? null : r.GetValue(transactionDetailsOrdinal).ToString()
                    });
                }

            }

            if (vm.Fines.Any(fine => fine.StudentUserId <= 0))
            {
                await r.CloseAsync();

                await using SqlCommand studentIdsCommand = new SqlCommand(@"
                    SELECT f.FineId, bi.StudentId
                    FROM dbo.Fines AS f
                    INNER JOIN dbo.BookIssues AS bi ON bi.IssueId = f.IssueId;", conn);

                await using SqlDataReader studentIdsReader = await studentIdsCommand.ExecuteReaderAsync();
                var studentIdsByFine = new Dictionary<int, int>();

                while (await studentIdsReader.ReadAsync())
                {
                    studentIdsByFine[Convert.ToInt32(studentIdsReader["FineId"])] =
                        Convert.ToInt32(studentIdsReader["StudentId"]);
                }

                foreach (var fine in vm.Fines.Where(fine => fine.StudentUserId <= 0))
                {
                    if (studentIdsByFine.TryGetValue(fine.FineId, out int studentId))
                        fine.StudentUserId = studentId;
                }
            }

            if (vm.Fines.Any(fine => !fine.DueDate.HasValue))
            {
                await r.CloseAsync();

                await using SqlCommand dueDatesCommand = new SqlCommand(@"
                    SELECT f.FineId, bi.DueDate
                    FROM dbo.Fines AS f
                    INNER JOIN dbo.BookIssues AS bi ON bi.IssueId = f.IssueId;", conn);

                await using SqlDataReader dueDatesReader = await dueDatesCommand.ExecuteReaderAsync();
                var dueDatesByFine = new Dictionary<int, DateTime?>();

                while (await dueDatesReader.ReadAsync())
                {
                    dueDatesByFine[Convert.ToInt32(dueDatesReader["FineId"])] =
                        dueDatesReader["DueDate"] == DBNull.Value
                            ? null
                            : Convert.ToDateTime(dueDatesReader["DueDate"]);
                }

                foreach (var fine in vm.Fines.Where(fine => !fine.DueDate.HasValue))
                {
                    if (dueDatesByFine.TryGetValue(fine.FineId, out DateTime? dueDate))
                        fine.DueDate = dueDate;
                }
            }

            vm.BookRequests.AddRange(await GetBookRequestsAsync());
            return vm;
        }

        private static int GetOptionalOrdinal(SqlDataReader reader, params string[] columnNames)
        {
            foreach (string columnName in columnNames)
            {
                try
                {
                    return reader.GetOrdinal(columnName);
                }
                catch (IndexOutOfRangeException)
                {
                }
            }

            return -1;
        }

        private async Task<List<BookRequestViewModel>> GetBookRequestsAsync()
        {
            var requests = new List<BookRequestViewModel>();
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();
            await using SqlCommand cmd = new SqlCommand("dbo.Admin_GetBookRequests", conn) { CommandType = CommandType.StoredProcedure };
            await using SqlDataReader r = await cmd.ExecuteReaderAsync();
            int returnDateOrdinal = -1;
            try
            {
                returnDateOrdinal = r.GetOrdinal("ReturnDate");
            }
            catch (IndexOutOfRangeException)
            {
            }

            while (await r.ReadAsync())
                requests.Add(new BookRequestViewModel { RequestId = Convert.ToInt32(r["RequestId"]), BookId = Convert.ToInt32(r["BookId"]), BookTitle = r["BookTitle"].ToString() ?? "", StudentUserId = Convert.ToInt32(r["StudentUserId"]), StudentName = r["StudentName"].ToString() ?? "", RequestDate = Convert.ToDateTime(r["RequestDate"]), PreferredDueDate = Convert.ToDateTime(r["PreferredDueDate"]), FinalDueDate = r["FinalDueDate"] == DBNull.Value ? null : Convert.ToDateTime(r["FinalDueDate"]), IssueDate = r["IssueDate"] == DBNull.Value ? null : Convert.ToDateTime(r["IssueDate"]), ReturnDate = returnDateOrdinal < 0 || r.IsDBNull(returnDateOrdinal) ? null : r.GetDateTime(returnDateOrdinal), Status = r["Status"].ToString() ?? "Pending" });
            return requests;
        }

        public async Task<AdminDashboardViewModel> GetBookRequestsPageAsync(int page, int pageSize)
        {
            page = Math.Max(1, page);
            pageSize = Math.Max(1, pageSize);

            var dashboard = new AdminDashboardViewModel
            {
                CurrentRequestPage = page
            };

            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            const string query = @"
                SELECT
                    r.RequestId,
                    r.BookId,
                    b.Title AS BookTitle,
                    r.StudentUserId,
                    CONCAT(u.FirstName, ' ', u.LastName) AS StudentName,
                    r.RequestDate,
                    r.PreferredDueDate,
                    r.FinalDueDate,
                    r.IssueDate,
                    i.ReturnDate,
                    r.Status,
                    COUNT(*) OVER() AS TotalRequestCount
                FROM dbo.BookRequests AS r
                INNER JOIN dbo.Books AS b ON b.BookId = r.BookId
                INNER JOIN dbo.Users AS u ON u.UserId = r.StudentUserId
                OUTER APPLY
                (
                    SELECT TOP (1) bi.ReturnDate
                    FROM dbo.BookIssues AS bi
                    INNER JOIN dbo.BookCopies AS bc ON bc.CopyId = bi.CopyId
                    WHERE bc.BookId = r.BookId
                      AND bi.StudentId = r.StudentUserId
                    ORDER BY CASE
                                 WHEN r.IssueDate IS NOT NULL
                                      AND CONVERT(date, bi.IssueDate) = CONVERT(date, r.IssueDate) THEN 0
                                 ELSE 1
                             END,
                             bi.IssueId DESC
                ) AS i
                ORDER BY CASE WHEN r.Status = 'Pending' THEN 0 ELSE 1 END, r.RequestDate DESC
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

            await using SqlCommand cmd = new SqlCommand(query, conn);
            cmd.Parameters.Add("@Offset", SqlDbType.Int).Value = (page - 1) * pageSize;
            cmd.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;

            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                dashboard.BookRequests.Add(new BookRequestViewModel
                {
                    RequestId = Convert.ToInt32(reader["RequestId"]),
                    BookId = Convert.ToInt32(reader["BookId"]),
                    BookTitle = reader["BookTitle"].ToString() ?? "",
                    StudentUserId = Convert.ToInt32(reader["StudentUserId"]),
                    StudentName = reader["StudentName"].ToString() ?? "",
                    RequestDate = Convert.ToDateTime(reader["RequestDate"]),
                    PreferredDueDate = Convert.ToDateTime(reader["PreferredDueDate"]),
                    FinalDueDate = reader["FinalDueDate"] == DBNull.Value ? null : Convert.ToDateTime(reader["FinalDueDate"]),
                    IssueDate = reader["IssueDate"] == DBNull.Value ? null : Convert.ToDateTime(reader["IssueDate"]),
                    ReturnDate = reader["ReturnDate"] == DBNull.Value ? null : Convert.ToDateTime(reader["ReturnDate"]),
                    Status = reader["Status"].ToString() ?? "Pending"
                });

                dashboard.TotalRequestPages = (int)Math.Ceiling(
                    Convert.ToInt32(reader["TotalRequestCount"]) / (double)pageSize);
            }

            return dashboard;
        }

        public async Task<AdminDashboardViewModel> GetBooksPageAsync(int page, int pageSize)
        {
            page = Math.Max(1, page);
            pageSize = Math.Max(1, pageSize);

            var dashboard = new AdminDashboardViewModel
            {
                CurrentPage = page
            };

            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            const string query = @"
                SELECT
                    b.BookId,
                    b.Title,
                    b.Author,
                    b.CoverImageUrl,
                    c.CategoryName AS Category,
                    COUNT(bc.CopyId) AS TotalQuantity,
                    SUM(CASE WHEN bc.Status = 'Available' THEN 1 ELSE 0 END) AS AvailableQuantity,
                    COUNT(*) OVER() AS TotalBookCount
                FROM dbo.Books AS b
                LEFT JOIN dbo.Categories AS c ON c.CategoryId = b.CategoryId
                LEFT JOIN dbo.BookCopies AS bc ON bc.BookId = b.BookId
                GROUP BY b.BookId, b.Title, b.Author, b.CoverImageUrl, c.CategoryName
                ORDER BY b.BookId
                OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

            await using SqlCommand cmd = new SqlCommand(query, conn);
            cmd.Parameters.Add("@Offset", SqlDbType.Int).Value = (page - 1) * pageSize;
            cmd.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;

            await using SqlDataReader reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                dashboard.Books.Add(MapBookItem(reader));
                dashboard.TotalBookCount = Convert.ToInt32(reader["TotalBookCount"]);
            }

            dashboard.TotalPages = (int)Math.Ceiling((double)dashboard.TotalBookCount / pageSize);
            return dashboard;
        }

        public async Task<List<BookItemViewModel>> GetBooksAsync()
        {
            var dashboard = await GetDashboardAsync();
            return dashboard.Books;
        }

        public async Task<BookFormViewModel?> GetBookByIdAsync(int bookId)
        {
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            await using SqlCommand cmd = new SqlCommand("dbo.Admin_GetBookById", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@BookId", SqlDbType.Int).Value = bookId;

            await using SqlDataReader r = await cmd.ExecuteReaderAsync();
            if (!await r.ReadAsync()) return null;

            return new BookFormViewModel
            {
                BookId = Convert.ToInt32(r["BookId"]),
                Title = r["Title"].ToString() ?? "",
                Author = r["Author"].ToString() ?? "",
                CoverImageUrl = r["CoverImageUrl"] == DBNull.Value ? null : r["CoverImageUrl"].ToString(),
                Category = r["Category"].ToString() ?? "",
                TotalQuantity = Convert.ToInt32(r["TotalQuantity"])
            };
        }

        public async Task CreateBookAsync(BookFormViewModel model)
        {
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            await using SqlCommand cmd = new SqlCommand("dbo.Admin_CreateBook", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@Title", SqlDbType.NVarChar, 200).Value = model.Title.Trim();
            cmd.Parameters.Add("@Author", SqlDbType.NVarChar, 150).Value = model.Author.Trim();
            cmd.Parameters.Add("@Category", SqlDbType.NVarChar, 100).Value = model.Category?.Trim() ?? "General";
            cmd.Parameters.Add("@TotalQuantity", SqlDbType.Int).Value = Math.Max(0, model.TotalQuantity);
            cmd.Parameters.Add("@CoverImageUrl", SqlDbType.NVarChar, 300).Value =
                string.IsNullOrWhiteSpace(model.CoverImageUrl) ? DBNull.Value : model.CoverImageUrl.Trim();

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UpdateBookAsync(BookFormViewModel model)
        {
            string? coverUrl = model.CoverImageUrl;
            if (string.IsNullOrWhiteSpace(coverUrl))
            {
                var existing = await GetBookByIdAsync(model.BookId);
                coverUrl = existing?.CoverImageUrl;
            }

            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            await using SqlCommand cmd = new SqlCommand("dbo.Admin_UpdateBook", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@BookId", SqlDbType.Int).Value = model.BookId;
            cmd.Parameters.Add("@Title", SqlDbType.NVarChar, 200).Value = model.Title.Trim();
            cmd.Parameters.Add("@Author", SqlDbType.NVarChar, 150).Value = model.Author.Trim();
            cmd.Parameters.Add("@Category", SqlDbType.NVarChar, 100).Value = model.Category?.Trim() ?? "General";
            cmd.Parameters.Add("@TotalQuantity", SqlDbType.Int).Value = Math.Max(0, model.TotalQuantity);
            cmd.Parameters.Add("@CoverImageUrl", SqlDbType.NVarChar, 300).Value =
                string.IsNullOrWhiteSpace(coverUrl) ? DBNull.Value : coverUrl.Trim();

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UpdateBookCoverImageAsync(int bookId, string coverImageUrl)
        {
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            await using SqlCommand cmd = new SqlCommand("dbo.Admin_UpdateBookCover", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@BookId", SqlDbType.Int).Value = bookId;
            cmd.Parameters.Add("@CoverImageUrl", SqlDbType.NVarChar, 300).Value = coverImageUrl;

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DeleteBookAsync(int bookId)
        {
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            await using SqlCommand cmd = new SqlCommand("dbo.Admin_DeleteBook", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@BookId", SqlDbType.Int).Value = bookId;

            try
            {
                await cmd.ExecuteNonQueryAsync();
            }
            catch (SqlException ex) when (ex.Number == 50010)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }
        }

        public async Task IssueBookAsync(int bookId, int studentUserId, DateTime dueDate)
        {
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            await using SqlCommand cmd = new SqlCommand("dbo.Admin_IssueBook", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@BookId", SqlDbType.Int).Value = bookId;
            cmd.Parameters.Add("@StudentUserId", SqlDbType.Int).Value = studentUserId;
            cmd.Parameters.Add("@DueDate", SqlDbType.Date).Value = dueDate.Date;

            try
            {
                await cmd.ExecuteNonQueryAsync();
            }
            catch (SqlException ex) when (ex.Number is 50019 or 50020 or 50021)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }
        }

        public async Task ReturnBookAsync(int issueId)
        {
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            await using SqlCommand cmd = new SqlCommand("dbo.Admin_ReturnBook", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@IssueId", SqlDbType.Int).Value = issueId;

            try
            {
                await cmd.ExecuteNonQueryAsync();
            }
            catch (SqlException ex) when (ex.Number == 50022)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }
        }

        public async Task MarkFinePaidAsync(int fineId)
        {
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            await using SqlCommand cmd = new SqlCommand("dbo.Admin_MarkFinePaid", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@FineId", SqlDbType.Int).Value = fineId;

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UpdateIssueDueDateAsync(int issueId, DateTime dueDate)
        {
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();

            await using SqlCommand cmd = new SqlCommand("dbo.Admin_UpdateIssueDueDate", conn)
            {
                CommandType = CommandType.StoredProcedure
            };
            cmd.Parameters.Add("@IssueId", SqlDbType.Int).Value = issueId;
            cmd.Parameters.Add("@DueDate", SqlDbType.Date).Value = dueDate.Date;

            try
            {
                await cmd.ExecuteNonQueryAsync();
            }
            catch (SqlException ex) when (ex.Number == 50023)
            {
                throw new InvalidOperationException(ex.Message, ex);
            }
        }

        private static BookItemViewModel MapBookItem(SqlDataReader r) => new()
        {
            BookId = Convert.ToInt32(r["BookId"]),
            Title = r["Title"].ToString() ?? "",
            Author = r["Author"].ToString() ?? "",
            CoverImageUrl = r["CoverImageUrl"] == DBNull.Value ? null : r["CoverImageUrl"].ToString(),
            Category = r["Category"].ToString() ?? "",
            TotalQuantity = Convert.ToInt32(r["TotalQuantity"]),
            AvailableQuantity = Convert.ToInt32(r["AvailableQuantity"])
        };

        public async Task ApproveBookRequestAsync(int requestId, DateTime dueDate, string? remarks)
        {
            await ExecuteRequestDecisionAsync("dbo.Admin_ApproveBookRequest", requestId, dueDate, remarks);
        }

        public async Task RejectBookRequestAsync(int requestId, string? remarks)
        {
            await ExecuteRequestDecisionAsync("dbo.Admin_RejectBookRequest", requestId, null, remarks);
        }

        private async Task ExecuteRequestDecisionAsync(string procedure, int requestId, DateTime? dueDate, string? remarks)
        {
            await using SqlConnection conn = _dbConnection.GetConnection();
            await conn.OpenAsync();
            await using SqlCommand cmd = new SqlCommand(procedure, conn) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.Add("@RequestId", SqlDbType.Int).Value = requestId;
            cmd.Parameters.Add("@DueDate", SqlDbType.Date).Value = dueDate?.Date ?? (object)DBNull.Value;
            try { await cmd.ExecuteNonQueryAsync(); }
            catch (SqlException ex) when (ex.Number is 50030 or 50031 or 50032 or 50034)
            { throw new InvalidOperationException(ex.Message, ex); }
        }
    }
}