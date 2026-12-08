using Decenea.Common.Enums;

namespace Decenea.Common.DataTransferObjects.User;

public class UserDto
{
    public string Id { get; set; }
    public string Email { get; set; }
    public string UserName { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string? MiddleName { get; set; }
    public string? PhoneNumber { get; set; }
    public UserRole Role { get; set; }
    public bool EmailConfirmed { get; set; }
    public string? Version { get; set; }
}