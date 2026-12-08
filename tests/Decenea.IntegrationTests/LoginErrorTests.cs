using Decenea.Common.Requests.User;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Regression tests for #10: login must not reveal whether an email is registered.</summary>
[Collection(ApiCollection.Name)]
public sealed class LoginErrorTests(DeceneaApiFactory factory)
{
    [Fact]
    public async Task Unknown_email_and_wrong_password_get_the_same_error()
    {
        var session = await ApiSession.CreateAsync(factory);

        var wrongPassword = await session.Auth.Login(new LoginUserRequest { Email = session.Email, Password = "Wrong-passw0rd" });
        var unknownEmail = await session.Auth.Login(new LoginUserRequest { Email = $"nobody-{Guid.NewGuid():N}@decenea.test", Password = "Wrong-passw0rd" });

        wrongPassword.IsError.ShouldBeTrue();
        unknownEmail.IsError.ShouldBeTrue();
        unknownEmail.Messages.ShouldBe(wrongPassword.Messages);
        unknownEmail.Messages.ShouldContainKeyAndValue("Auth.InvalidCredentials", "Invalid email or password.");
    }
}
