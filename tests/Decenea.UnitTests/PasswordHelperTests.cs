using Decenea.Application.Helpers;

namespace Decenea.UnitTests;

public sealed class PasswordHelperTests
{
    private readonly PasswordHelper _helper = new("pepper"u8.ToArray());

    [Fact]
    public void Verifies_the_password_it_hashed()
    {
        var hash = _helper.HashPassword("Passw0rd!x");

        _helper.VerifyPassword("Passw0rd!x", hash).ShouldBeTrue();
        _helper.VerifyPassword("Passw0rd!y", hash).ShouldBeFalse();
    }

    [Fact]
    public void A_different_pepper_rejects_the_hash()
    {
        var hash = _helper.HashPassword("Passw0rd!x");

        new PasswordHelper("other"u8.ToArray()).VerifyPassword("Passw0rd!x", hash).ShouldBeFalse();
    }

    [Theory]
    [InlineData("short1!")]
    [InlineData("alllowercase1!")]
    [InlineData("ALLUPPERCASE1!")]
    [InlineData("NoDigitsHere!")]
    [InlineData("NoSymbols123")]
    public void Rejects_weak_passwords(string password)
    {
        _helper.ValidatePassword(password).IsError.ShouldBeTrue();
    }

    [Fact]
    public void Accepts_a_strong_password()
    {
        _helper.ValidatePassword("Passw0rd!x").IsError.ShouldBeFalse();
    }
}
