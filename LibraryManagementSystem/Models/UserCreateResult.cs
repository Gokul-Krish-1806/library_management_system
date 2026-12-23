namespace LibraryManagementPortal.Models
{
    public sealed class UserCreateResult
    {
        public int UserId { get; init; }
        public string ResultCode { get; init; } = string.Empty;
    }
}
