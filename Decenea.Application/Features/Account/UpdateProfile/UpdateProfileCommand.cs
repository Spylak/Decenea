using Decenea.Common.DataTransferObjects.User;
using FastEndpoints;

namespace Decenea.Application.Features.Account.UpdateProfile;

public class UpdateProfileCommand : ICommand<ErrorOr<UserDto>>
{
    public required string UserId { get; init; }
    public string? Version { get; init; }
    public required string FirstName { get; init; }
    public string MiddleName { get; init; } = string.Empty;
    public required string LastName { get; init; }
    public string? UserName { get; init; }
    public string? PhoneNumber { get; init; }
}
