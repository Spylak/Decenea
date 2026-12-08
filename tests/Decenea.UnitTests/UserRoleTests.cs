using Decenea.Common.Enums;

namespace Decenea.UnitTests;

/// <summary>Regression tests for #5: every role must map to its own value.</summary>
public sealed class UserRoleTests
{
    [Fact]
    public void Every_role_has_a_distinct_value()
    {
        var values = Enum.GetValues<UserRole>().Select(r => (int)r).ToList();

        values.ShouldBeUnique();
        values.Count.ShouldBe(Enum.GetNames<UserRole>().Length);
    }

    [Theory]
    [InlineData(UserRole.SuperAdmin, 1)]
    [InlineData(UserRole.Admin, 2)]
    [InlineData(UserRole.Member, 3)]
    [InlineData(UserRole.Guest, 4)]
    public void Stored_role_values_do_not_change(UserRole role, int stored)
    {
        // Users.Role is persisted as this integer.
        ((int)role).ShouldBe(stored);
    }

    [Fact]
    public void Guest_is_not_an_authorized_role()
    {
        UserRoleExtensions.GetAuthorizedRoles().ShouldNotContain(nameof(UserRole.Guest));
        UserRoleExtensions.GetAuthorizedRoles().ShouldContain(nameof(UserRole.Member));
    }
}
