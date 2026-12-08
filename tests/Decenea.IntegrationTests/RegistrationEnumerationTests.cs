using Decenea.Common.Apis;
using Decenea.Common.Requests.User;
using Decenea.IntegrationTests.Infrastructure;
using Refit;

namespace Decenea.IntegrationTests;

/// <summary>Regression tests for #49: registration does not reveal whether an email is registered.</summary>
[Collection(ApiCollection.Name)]
public sealed class RegistrationEnumerationTests(DeceneaApiFactory factory)
{
    private IUserApi Anonymous() => RestService.ForGenerated<IUserApi>(ApiSession.CreateClient(factory), ApiSession.RefitSettings);

    private static RegisterUserRequest Registration(string email, string password = "An0ther-Passw0rd!") => new()
    {
        Email = email,
        UserName = "someone",
        FirstName = "Some",
        LastName = "One",
        MiddleName = "S",
        PhoneNumber = "0",
        Password = password
    };

    [Fact]
    public async Task New_and_taken_addresses_get_the_same_response()
    {
        var existing = await ApiSession.CreateAsync(factory);

        var taken = await Anonymous().Register(Registration(existing.Email));
        var fresh = await Anonymous().Register(Registration($"{Guid.NewGuid():N}@decenea.test"));

        taken.IsError.ShouldBeFalse();
        taken.Messages.ShouldBeEmpty();
        taken.Data!.Message.ShouldBe(fresh.Data!.Message);
    }

    [Fact]
    public async Task A_taken_address_notifies_its_owner_and_changes_nothing()
    {
        var existing = await ApiSession.CreateAsync(factory);

        await Anonymous().Register(Registration(existing.Email, "An0ther-Passw0rd!"));

        await Eventually.GetAsync(() => Task.FromResult(factory.Emails.To(existing.Email)),
            m => m.Any(e => e.Subject.Contains("Someone tried")));
        (await existing.Auth.Login(new LoginUserRequest { Email = existing.Email, Password = "An0ther-Passw0rd!" })).IsError.ShouldBeTrue();
        await existing.LoginAsync();
    }
}
