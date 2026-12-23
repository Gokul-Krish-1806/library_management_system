
using Microsoft.Data.SqlClient;
using System.Data;
using LibraryManagementPortal.Data;
using LibraryManagementPortal.Models;
using LibraryManagementPortal.Interfaces;

namespace LibraryManagementPortal.Repositories
{
    public class StudentRepository : IStudentRepository
    {
        private readonly DbConnection _dbConnection;

        public StudentRepository(DbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        // Get all student accounts
        public async Task<List<Student>> GetAllStudentsAsync()
        {
            List<Student> students = new();

            using SqlConnection connection = _dbConnection.GetConnection();

            using SqlCommand command = new SqlCommand(
                "sp_GetAllStudents", connection);

            command.CommandType = CommandType.StoredProcedure;

            await connection.OpenAsync();

            using SqlDataReader reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                students.Add(new Student
                {
                    UserID = Convert.ToInt32(reader["UserID"]),
                    FirstName = reader["FirstName"].ToString() ?? "",
                    LastName = reader["LastName"].ToString() ?? "",
                    Username = reader["Username"].ToString() ?? "",
                    Email = reader["Email"].ToString() ?? "",
                    IsActive = Convert.ToBoolean(reader["IsActive"])
                });
            }

            return students;
        }

        // Activate or deactivate student account
        public async Task<bool> UpdateStudentStatusAsync(int userID, bool isActive)
        {
            using SqlConnection connection = _dbConnection.GetConnection();

            using SqlCommand command = new SqlCommand(
                "sp_UpdateStudentStatus", connection);

            command.CommandType = CommandType.StoredProcedure;

            command.Parameters.Add("@UserID", SqlDbType.Int).Value = userID;
            command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = isActive;

            await connection.OpenAsync();

            object? result = await command.ExecuteScalarAsync();

            return result != null && Convert.ToInt32(result) > 0;
        }
    }
}
