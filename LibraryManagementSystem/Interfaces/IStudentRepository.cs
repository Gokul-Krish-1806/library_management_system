using LibraryManagementPortal.Models;

namespace LibraryManagementPortal.Interfaces
{
    public interface IStudentRepository
    {
        Task<List<Student>> GetAllStudentsAsync();

        Task<bool> UpdateStudentStatusAsync(int userID, bool isActive);
    }
}