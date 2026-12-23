using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using LibraryManagementPortal.Data;
using LibraryManagementPortal.Interfaces;
using LibraryManagementPortal.Models;

namespace LibraryManagementPortal.Repositories
{
    public class UserRepository : IUserRepository
    {
        private readonly DbConnection _dbConnection;

        public UserRepository(DbConnection dbConnection)
        {
            _dbConnection = dbConnection;
        }

        public async Task<ApplicationUser?> GetByUsernameAsync(string username)
        {
            await using SqlConnection connection = _dbConnection.GetConnection();
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand("dbo.User_GetByUsername", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.Add("@Username", SqlDbType.VarChar, 100).Value = username;

            await using SqlDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return null;

            return new ApplicationUser
            {
                UserId = Convert.ToInt32(reader["UserId"]),
                FirstName = reader["FirstName"].ToString() ?? "",
                LastName = reader["LastName"].ToString() ?? "",
                DateOfBirth = Convert.ToDateTime(reader["DateOfBirth"]),
                Gender = reader["Gender"].ToString() ?? "",
                PhoneNumber = Convert.ToString(reader["PhoneNumber"]) ?? "",
                Email = reader["Email"].ToString() ?? "",
                Address = reader["Address"].ToString() ?? "",
                State = reader["State"].ToString() ?? "",
                City = reader["City"].ToString() ?? "",
                Username = reader["Username"].ToString() ?? "",
                PasswordHash = reader["PasswordHash"].ToString() ?? "",
                Role = reader["Role"].ToString() ?? "Student",
                IsActive = Convert.ToBoolean(reader["IsActive"])
            };
        }

        public async Task<bool> UserExistsAsync(string username, string email)
        {
            await using SqlConnection connection = _dbConnection.GetConnection();
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand("dbo.User_CheckExists", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.Add("@Username", SqlDbType.VarChar, 100).Value = username;
            command.Parameters.Add("@Email", SqlDbType.VarChar, 256).Value = email;

            object? result = await command.ExecuteScalarAsync();
            return result != null && result != DBNull.Value && Convert.ToBoolean(result);
        }

        public async Task<bool> FieldExistsAsync(string fieldName, string value)
        {
            await using SqlConnection connection = _dbConnection.GetConnection();
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand("dbo.User_CheckField", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.Add("@FieldName", SqlDbType.NVarChar, 50).Value = fieldName;
            command.Parameters.Add("@FieldValue", SqlDbType.NVarChar, 500).Value = value;

            object? result = await command.ExecuteScalarAsync();
            return result != null && result != DBNull.Value && Convert.ToBoolean(result);
        }

        public async Task<UserCreateResult> CreateAsync(ApplicationUser user)
        {
            if (!long.TryParse(user.PhoneNumber, out long phoneNumber))
                throw new ArgumentException("Phone number must contain a valid numeric value.");

            await using SqlConnection connection = _dbConnection.GetConnection();
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand("dbo.User_Create", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.Add("@FirstName", SqlDbType.VarChar, 100).Value = user.FirstName;
            command.Parameters.Add("@LastName", SqlDbType.VarChar, 100).Value = user.LastName;
            command.Parameters.Add("@DateOfBirth", SqlDbType.Date).Value = user.DateOfBirth.Date;
            command.Parameters.Add("@Gender", SqlDbType.VarChar, 20).Value = user.Gender;
            command.Parameters.Add("@PhoneNumber", SqlDbType.BigInt).Value = phoneNumber;
            command.Parameters.Add("@Email", SqlDbType.VarChar, 256).Value = user.Email;
            command.Parameters.Add("@Address", SqlDbType.VarChar, 500).Value = user.Address;
            command.Parameters.Add("@State", SqlDbType.VarChar, 100).Value = user.State;
            command.Parameters.Add("@City", SqlDbType.VarChar, 100).Value = user.City;
            command.Parameters.Add("@Username", SqlDbType.VarChar, 100).Value = user.Username;
            command.Parameters.Add("@PasswordHash", SqlDbType.VarChar, 500).Value = user.PasswordHash;
            command.Parameters.Add("@Role", SqlDbType.VarChar, 20).Value = user.Role;
            command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = user.IsActive;

            await using SqlDataReader reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return new UserCreateResult { ResultCode = "FAILED" };

            return new UserCreateResult
            {
                UserId = reader["UserId"] != DBNull.Value ? Convert.ToInt32(reader["UserId"]) : 0,
                ResultCode = reader["ResultCode"]?.ToString() ?? "FAILED"
            };
        }

        public async Task UpdatePasswordHashAsync(int userId, string passwordHash)
        {
            await using SqlConnection connection = _dbConnection.GetConnection();
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand("dbo.User_UpdatePasswordHash", connection)
            {
                CommandType = CommandType.StoredProcedure
            };
            command.Parameters.Add("@UserId", SqlDbType.Int).Value = userId;
            command.Parameters.Add("@PasswordHash", SqlDbType.VarChar, 500).Value = passwordHash;

            await command.ExecuteNonQueryAsync();
        }

        public async Task<IReadOnlyList<string>> GetStatesAsync()
        {
            var states = new List<string>();
            await using SqlConnection connection = _dbConnection.GetConnection();
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand(
                "SELECT StateName FROM dbo.States ORDER BY StateName;", connection);

            await using SqlDataReader reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                states.Add(reader.GetString(0));

            return states;
        }

        public async Task<IReadOnlyList<string>> GetCitiesByStateAsync(string stateName)
        {
            var cities = new List<string>();
            await using SqlConnection connection = _dbConnection.GetConnection();
            await connection.OpenAsync();

            await using SqlCommand command = new SqlCommand(@"
                SELECT c.CityName
                FROM dbo.Cities c
                INNER JOIN dbo.States s ON s.StateId = c.StateId
                WHERE s.StateName = @StateName
                ORDER BY c.CityName;", connection);
            command.Parameters.Add("@StateName", SqlDbType.VarChar, 100).Value = stateName;

            await using SqlDataReader reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                cities.Add(reader.GetString(0));

            return cities;
        }

        public async Task SubmitBookRequestAsync(int studentUserId, int bookId, DateTime preferredDueDate)
        {
            await using SqlConnection connection = _dbConnection.GetConnection();
            await connection.OpenAsync();
            await using SqlCommand command = new SqlCommand("dbo.Student_SubmitBookRequest", connection)
            { CommandType = CommandType.StoredProcedure };
            command.Parameters.Add("@StudentUserId", SqlDbType.Int).Value = studentUserId;
            command.Parameters.Add("@BookId", SqlDbType.Int).Value = bookId;
            command.Parameters.Add("@PreferredDueDate", SqlDbType.Date).Value = preferredDueDate.Date;
            try { await command.ExecuteNonQueryAsync(); }
            catch (SqlException ex) when (ex.Number is 50024 or 50025 or 50026)
            { throw new InvalidOperationException(ex.Message, ex); }
        }
    }
}