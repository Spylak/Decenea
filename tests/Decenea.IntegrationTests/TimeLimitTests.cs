using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.Requests.Answer;
using Decenea.Common.Requests.Test;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Regression tests for #3: the time limit is enforced by the server.</summary>
[Collection(ApiCollection.Name)]
public sealed class TimeLimitTests(DeceneaApiFactory factory)
{
    [Fact]
    public async Task Opening_a_test_starts_the_clock()
    {
        var scenario = await TestScenario.CreateAsync(factory, minutesToComplete: 30);
        var before = DateTime.UtcNow;

        var active = (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;

        active.StartingTime.ShouldNotBeNull().ShouldBe(before, TimeSpan.FromSeconds(10));
        active.EndTime.ShouldNotBeNull().ShouldBe(active.StartingTime.Value.AddMinutes(30), TimeSpan.FromSeconds(1));
        active.SecondsRemaining.ShouldNotBeNull().ShouldBeInRange(29 * 60, 30 * 60);

        var attempt = (await factory.TestUsersAsync(scenario.Test.Id)).ShouldHaveSingleItem();
        attempt.EndTime.ShouldBe(active.EndTime.Value, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task Reopening_does_not_restart_the_clock()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var first = (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;

        var second = (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;

        second.EndTime.ShouldBe(first.EndTime);
    }

    [Fact]
    public async Task Answers_after_the_deadline_are_rejected()
    {
        var (scenario, questionId) = await OpenAsync();
        await factory.SetAttemptEndTimeAsync(scenario.Test.Id, scenario.Taker.UserId, DateTime.UtcNow.AddMinutes(-5));

        var late = await SubmitAsync(scenario, questionId);

        late.IsError.ShouldBeTrue();
        late.Messages.Keys.ShouldContain("Test.TimeUp");
        var active = (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;
        active.TestAnswers.ShouldBeEmpty();
        active.SecondsRemaining.ShouldBe(0);
    }

    [Fact]
    public async Task Answers_within_the_grace_period_are_accepted()
    {
        var (scenario, questionId) = await OpenAsync();
        await factory.SetAttemptEndTimeAsync(scenario.Test.Id, scenario.Taker.UserId, DateTime.UtcNow.AddSeconds(-5));

        var justInTime = await SubmitAsync(scenario, questionId);

        justInTime.IsError.ShouldBeFalse(string.Join(", ", justInTime.Messages.Values));
    }

    private async Task<(TestScenario, string)> OpenAsync()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var active = await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });
        return (scenario, active.Data!.Questions.First().Id!);
    }

    private static Task<Common.Common.ApiResponseResult<List<TestAnswerDto>>> SubmitAsync(TestScenario scenario, string questionId) =>
        scenario.Taker.Tests.UpsertTestAnswers(new UpsertAnswersRequest
        {
            TestId = scenario.Test.Id,
            Answers = [new TestAnswerDto { QuestionId = questionId, SerializedQuestionContent = TestScenario.Answer("Q", ["Paris", "Lyon"], "Paris") }]
        });
}
