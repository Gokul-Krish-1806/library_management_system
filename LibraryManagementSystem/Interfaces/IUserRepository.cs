using System.Collections.Generic;
using System.Threading.Tasks;
using LibraryManagementPortal.Models;
using LibraryManagementPortal.ViewModels;

namespace LibraryManagementPortal.Interfaces
{
    public interface IUserRepository
    {
        Task<ApplicationUser?> GetByUsernameAsync(string username);
        Task<ApplicationUser?> GetByIdAsync(int userId);
        Task<bool> UserExistsAsync(string username, string email);
        Task<bool> FieldExistsAsync(string fieldName, string value);
        Task<UserCreateResult> CreateAsync(ApplicationUser user);
        Task UpdatePasswordHashAsync(int userId, string passwordHash);
        Task<bool> UpdateProfileAsync(int userId, ApplicationUser user);
        Task<(StudentPortalViewModel Summary, List<StudentBorrowingHistoryViewModel> History)> GetAccountActivityAsync(int studentUserId);
        Task<IReadOnlyList<string>> GetStatesAsync();
        Task<IReadOnlyList<string>> GetCitiesByStateAsync(string stateName);
        Task SubmitBookRequestAsync(int studentUserId, int bookId, DateTime preferredDueDate);
    }
}