using Decenea.Application.Options;

namespace Decenea.UnitTests;

public sealed class AuthOptionsTests
{
    [Fact]
    public void Valid_options_produce_no_errors()
    {
        AuthOptions.Validate(new AuthOptions
        {
            JWTSigningKey = new string('k', AuthOptions.MinimumSigningKeyLength),
            Pepper = Convert.ToBase64String("pepper"u8.ToArray())
        }).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("", "cGVwcGVy")]
    [InlineData("too-short", "cGVwcGVy")]
    [InlineData("0123456789abcdef0123456789abcdef", "")]
    [InlineData("0123456789abcdef0123456789abcdef", "not base64!")]
    public void Missing_or_weak_secrets_are_reported(string signingKey, string pepper)
    {
        AuthOptions.Validate(new AuthOptions { JWTSigningKey = signingKey, Pepper = pepper }).ShouldNotBeEmpty();
    }
}
