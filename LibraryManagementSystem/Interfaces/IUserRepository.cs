using System.Collections.Generic;
using System.Threading.Tasks;
using LibraryManagementPortal.Models;

namespace LibraryManagementPortal.Interfaces
{
    public interface IUserRepository
    {
        Task<ApplicationUser?> GetByUsernameAsync(string username);
        Task<bool> UserExistsAsync(string username, string email);
        Task<bool> FieldExistsAsync(string fieldName, string value);
        Task<UserCreateResult> CreateAsync(ApplicationUser user);
        Task UpdatePasswordHashAsync(int userId, string passwordHash);
        Task<IReadOnlyList<string>> GetStatesAsync();
        Task<IReadOnlyList<string>> GetCitiesByStateAsync(string stateName);
        Task SubmitBookRequestAsync(int studentUserId, int bookId, DateTime preferredDueDate);
    }
}