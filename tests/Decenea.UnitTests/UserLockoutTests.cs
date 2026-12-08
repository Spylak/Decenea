using Decenea.Domain.Aggregates.UserAggregate;

namespace Decenea.UnitTests;

public sealed class UserLockoutTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static User NewUser() => User.Create("F", "u@x.test", "u", "L", "M", "0", "hash").Value;

    [Fact]
    public void New_users_can_be_locked_out_but_are_not_locked()
    {
        var user = NewUser();

        user.LockoutEnabled.ShouldBeTrue();
        user.IsLockedOut(Now).ShouldBeFalse();
    }

    [Fact]
    public void Locks_after_the_maximum_failed_attempts()
    {
        var user = NewUser();

        for (var i = 0; i < User.MaxFailedAccessAttempts - 1; i++)
            user.RegisterFailedLogin(Now);
        user.IsLockedOut(Now).ShouldBeFalse();

        user.RegisterFailedLogin(Now);

        user.IsLockedOut(Now).ShouldBeTrue();
        user.LockoutEnd.ShouldBe(Now.Add(User.LockoutDuration));
        user.IsLockedOut(Now.Add(User.LockoutDuration).AddSeconds(1)).ShouldBeFalse();
    }

    [Fact]
    public void Successful_login_resets_the_counter()
    {
        var user = NewUser();
        for (var i = 0; i < User.MaxFailedAccessAttempts - 1; i++)
            user.RegisterFailedLogin(Now);

        user.RegisterSuccessfulLogin();
        user.RegisterFailedLogin(Now);

        user.AccessFailedCount.ShouldBe(1);
        user.IsLockedOut(Now).ShouldBeFalse();
    }

    [Fact]
    public void Users_with_lockout_disabled_are_never_locked()
    {
        var user = NewUser();
        user.LockoutEnabled = false;

        for (var i = 0; i < User.MaxFailedAccessAttempts * 2; i++)
            user.RegisterFailedLogin(Now);

        user.IsLockedOut(Now).ShouldBeFalse();
    }
}
