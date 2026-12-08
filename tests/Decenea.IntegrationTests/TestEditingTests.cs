using Decenea.Common.Requests.Test;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Regression tests: authors can edit their tests.</summary>
[Collection(ApiCollection.Name)]
public sealed class TestEditingTests(DeceneaApiFactory factory)
{
    [Fact]
    public async Task Author_can_rename_a_test()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var current = (await scenario.Author.Tests.Get(new GetTestRequest { Id = scenario.Test.Id })).Data!;

        var updated = await scenario.Author.Tests.Update(new UpdateTestRequest
        {
            Id = current.Id,
            Title = "Renamed",
            Description = current.Description,
            MinutesToComplete = current.MinutesToComplete,
            Version = current.Version!
        });

        updated.IsError.ShouldBeFalse(string.Join(", ", updated.Messages.Values));
        (await scenario.Author.Tests.Get(new GetTestRequest { Id = scenario.Test.Id })).Data!.Title.ShouldBe("Renamed");
    }
}
