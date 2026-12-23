
using System.ComponentModel.DataAnnotations;

namespace LibraryManagementPortal.ViewModels
{
    public class RegistrationViewModel
    {
        [Required(ErrorMessage = "First name is required.")]
        [StringLength(100, ErrorMessage = "First name cannot exceed 100 characters.")]
        public string FirstName { get; set; } = string.Empty;


        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(100, ErrorMessage = "Last name cannot exceed 100 characters.")]
        public string LastName { get; set; } = string.Empty;


        [Required(ErrorMessage = "Date of birth is required.")]
        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }


        [Required(ErrorMessage = "Please select gender.")]
        [RegularExpression("^(Male|Female|Other)$",
            ErrorMessage = "Please select a valid gender.")]
        public string Gender { get; set; } = string.Empty;


        [Required(ErrorMessage = "Phone number is required.")]
        [RegularExpression(@"^[6-9]\d{9}$",
            ErrorMessage = "Enter a valid 10-digit Indian mobile number.")]
        public string PhoneNumber { get; set; } = string.Empty;


        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;


        [Required(ErrorMessage = "Address is required.")]
        [StringLength(500, ErrorMessage = "Address cannot exceed 500 characters.")]
        public string Address { get; set; } = string.Empty;


        [Required(ErrorMessage = "Please select state.")]
        [StringLength(100)]
        public string State { get; set; } = string.Empty;


        [Required(ErrorMessage = "Please select city.")]
        [StringLength(100)]
        public string City { get; set; } = string.Empty;


        // Role is assigned by the controller.
        public string Role { get; set; } = string.Empty;


        [Required(ErrorMessage = "Username is required.")]
        [StringLength(100, MinimumLength = 4,
            ErrorMessage = "Username must contain 4 to 100 characters.")]
        public string Username { get; set; } = string.Empty;


        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, MinimumLength = 8,
            ErrorMessage = "Password must contain at least 8 characters.")]
        [RegularExpression(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z0-9]).{8,100}$",
            ErrorMessage = "Password must contain uppercase, lowercase, number and special character.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;


        [Required(ErrorMessage = "Confirm password is required.")]
        [Compare("Password",
            ErrorMessage = "Password and confirm password do not match.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
