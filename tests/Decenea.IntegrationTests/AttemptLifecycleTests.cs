using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.Enums;
using Decenea.Common.Requests.Answer;
using Decenea.Common.Requests.Test;
using Decenea.Domain.Aggregates.TestAggregate;
using Decenea.Infrastructure.Outbox;
using Decenea.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Decenea.IntegrationTests;

/// <summary>Tests for #27: attempts are started, submitted and expired.</summary>
[Collection(ApiCollection.Name)]
public sealed class AttemptLifecycleTests(DeceneaApiFactory factory)
{
    private async Task<(TestScenario Scenario, string QuestionId)> OpenAsync()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var active = await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });
        active.Data!.Status.ShouldBe(AttemptStatus.InProgress);
        return (scenario, active.Data.Questions.First().Id!);
    }

    private static Task<Common.Common.ApiResponseResult<List<TestAnswerDto>>> AnswerAsync(TestScenario scenario, string questionId, string picked) =>
        scenario.Taker.Tests.UpsertTestAnswers(new UpsertAnswersRequest
        {
            TestId = scenario.Test.Id,
            Answers = [new TestAnswerDto { QuestionId = questionId, SerializedQuestionContent = TestScenario.Answer("Q", ["Paris", "Lyon"], picked) }]
        });

    private Task<TestUser> AttemptAsync(TestScenario scenario) =>
        factory.QueryAsync(db => db.Set<TestUser>().AsNoTracking().SingleAsync(u => u.TestId == scenario.Test.Id));

    [Fact]
    public async Task Submitting_locks_the_answers()
    {
        var (scenario, questionId) = await OpenAsync();
        (await AnswerAsync(scenario, questionId, "Paris")).IsError.ShouldBeFalse();

        var submitted = await scenario.Taker.Tests.Submit(new SubmitTestRequest { TestId = scenario.Test.Id });

        submitted.IsError.ShouldBeFalse(string.Join(", ", submitted.Messages.Values));
        submitted.Data!.Status.ShouldBe(AttemptStatus.Submitted);
        submitted.Data.FinishedAt.ShouldNotBeNull();

        var late = await AnswerAsync(scenario, questionId, "Lyon");
        late.Messages.Keys.ShouldContain("Test.AttemptClosed");

        var reopened = (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;
        reopened.Status.ShouldBe(AttemptStatus.Submitted);
        reopened.SecondsRemaining.ShouldBe(0);
        TestScenario.PickedChoice(reopened.TestAnswers.ShouldHaveSingleItem().SerializedQuestionContent).ShouldBe("Paris");
    }

    [Fact]
    public async Task Submitting_twice_is_rejected()
    {
        var (scenario, _) = await OpenAsync();
        await scenario.Taker.Tests.Submit(new SubmitTestRequest { TestId = scenario.Test.Id });

        var again = await scenario.Taker.Tests.Submit(new SubmitTestRequest { TestId = scenario.Test.Id });

        again.Messages.Keys.ShouldContain("Test.AttemptClosed");
    }

    [Fact]
    public async Task Submitting_an_unopened_test_is_rejected()
    {
        var scenario = await TestScenario.CreateAsync(factory);

        var submitted = await scenario.Taker.Tests.Submit(new SubmitTestRequest { TestId = scenario.Test.Id });

        submitted.Messages.Keys.ShouldContain("Test.AttemptNotFound");
    }

    [Fact]
    public async Task Overdue_attempts_expire_when_the_taker_returns()
    {
        var (scenario, _) = await OpenAsync();
        await factory.SetAttemptEndTimeAsync(scenario.Test.Id, scenario.Taker.UserId, DateTime.UtcNow.AddMinutes(-5));

        var reopened = (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;

        reopened.Status.ShouldBe(AttemptStatus.Expired);
    }

    [Fact]
    public async Task The_expiry_job_closes_abandoned_attempts_and_records_an_event()
    {
        var (scenario, _) = await OpenAsync();
        await factory.SetAttemptEndTimeAsync(scenario.Test.Id, scenario.Taker.UserId, DateTime.UtcNow.AddMinutes(-5));

        var expired = await Eventually.GetAsync(() => AttemptAsync(scenario), a => a.Status == AttemptStatus.Expired);

        expired.FinishedAt.ShouldNotBeNull().ShouldBe(expired.EndTime, TimeSpan.FromMilliseconds(1));
        var events = await factory.QueryAsync(db => db.Set<OutboxMessage>().AsNoTracking()
            .Where(m => m.Type.Contains(nameof(TestAttemptFinished))).ToListAsync());
        events.ShouldContain(m => m.DomainEvent.Contains(expired.Id));
    }
}
