
namespace LibraryManagementPortal.Models
{
    public class ApplicationUser
    {
        public int UserId { get; set; }

        public string FirstName { get; set; } = "";

        public string LastName { get; set; } = "";

        public DateTime DateOfBirth { get; set; }

        public string Gender { get; set; } = "";

        public string PhoneNumber { get; set; } = "";

        public string Email { get; set; } = "";

        public string Address { get; set; } = "";

        public string State { get; set; } = "";

        public string City { get; set; } = "";

        public string Username { get; set; } = "";

        public string PasswordHash { get; set; } = "";

        public string Role { get; set; } = "Student";

        public bool IsActive { get; set; } = true;
    }
}
