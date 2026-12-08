using Decenea.Common.Requests.Test;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Regression tests for #4: every taker who opens a test gets their own attempt.</summary>
[Collection(ApiCollection.Name)]
public sealed class TestRegistrationTests(DeceneaApiFactory factory)
{
    [Fact]
    public async Task Every_taker_who_opens_the_test_is_registered()
    {
        var scenario = await TestScenario.CreateAsync(factory, takers: 3);

        foreach (var taker in scenario.Takers)
        {
            var active = await taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });
            active.IsError.ShouldBeFalse(string.Join(", ", active.Messages.Values));
        }

        var testUsers = await factory.TestUsersAsync(scenario.Test.Id);
        testUsers.Select(u => u.UserId).ShouldBe(scenario.Takers.Select(t => t.UserId), ignoreOrder: true);
    }

    [Fact]
    public async Task Opening_the_test_again_does_not_create_a_second_attempt()
    {
        var scenario = await TestScenario.CreateAsync(factory);

        for (var i = 0; i < 3; i++)
            (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).IsError.ShouldBeFalse();

        (await factory.TestUsersAsync(scenario.Test.Id)).ShouldHaveSingleItem().UserId.ShouldBe(scenario.Taker.UserId);
    }
}
