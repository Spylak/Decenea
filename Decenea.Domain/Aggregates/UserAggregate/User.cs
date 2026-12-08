using ErrorOr;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.TestAggregate;
using Decenea.Domain.Common;

namespace Decenea.Domain.Aggregates.UserAggregate;

public class User : AuditableAggregateRoot
{
    public const int MaxFailedAccessAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private List<TestUser> _testUsers = new ();
    public IReadOnlyCollection<TestUser> TestUsers  => _testUsers.AsReadOnly();
    
    private List<Test> _tests = new ();
    public IReadOnlyCollection<Test> Tests => _tests.AsReadOnly();
    private readonly List<string> _userClaimIds = new ();
    private readonly List<string> _userTokenIds = new ();
    public int? CountryId { get; set; }
    public required UserRole Role { get; set; }
    public required string Email { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string MiddleName { get; set; }
    
    public required string PasswordHash { get; set; }
    public string FullName => $"{FirstName} {MiddleName} {LastName}";
    public string? UserName { get; set; }
    public string? Title { get; set; }
    public string? NormalizedUserName { get; set; }
    public string? NormalizedEmail { get; set; }
    public bool EmailConfirmed { get; set; }
    public string? PhoneNumber { get; set; }
    public bool PhoneNumberConfirmed { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public DateTime? LockoutEnd { get; set; }
    public bool LockoutEnabled { get; set; }
    public int AccessFailedCount { get; set; }
    public DateTime? LastAccessFailed { get; set; }
    public bool IsVerified { get; set; }
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiryTime { get; set; }
    public DateTime? DateVerified { get; set; }
    public static ErrorOr<User> Create(string firstName,
        string email,
        string userName,
        string lastName,
        string middleName,
        string phoneNumber,
        string passHash)
    {
        var user = new User()
        {
            FirstName = firstName,
            Email = email,
            UserName = userName,
            LastName = lastName,
            MiddleName = middleName,
            PhoneNumber = phoneNumber,
            Role = UserRole.Guest,
            PasswordHash = passHash,
            LockoutEnabled = true
        };
        
        return user;
    }
    
    /// <summary>Locked while <see cref="LockoutEnd"/> is in the future. <see cref="LockoutEnabled"/> only allows locking.</summary>
    public bool IsLockedOut(DateTime nowUtc) => LockoutEnd is { } end && end > nowUtc;

    public void RegisterFailedLogin(DateTime nowUtc)
    {
        LastAccessFailed = nowUtc;
        if (!LockoutEnabled)
            return;

        AccessFailedCount++;
        if (AccessFailedCount >= MaxFailedAccessAttempts)
        {
            LockoutEnd = nowUtc.Add(LockoutDuration);
            AccessFailedCount = 0;
        }
    }

    public void RegisterSuccessfulLogin()
    {
        AccessFailedCount = 0;
        LockoutEnd = null;
    }

    public static ErrorOr<User> Update(User user, string firstName,
        string email,
        string userName,
        string lastName,
        string middleName,
        string phoneNumber)
    {
        user.FirstName = firstName;
        user.Email = email;
        user.UserName = userName;
        user.LastName = lastName;
        user.MiddleName = middleName;
        user.PhoneNumber = phoneNumber;
        
        return user;
    }
}   