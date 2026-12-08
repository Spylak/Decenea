using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.DataTransferObjects.Question;
using Decenea.Common.Enums;
using Decenea.Common.Requests.Answer;
using Decenea.Common.Requests.Test;
using Decenea.Domain.Aggregates.TestAggregate;
using Decenea.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Decenea.IntegrationTests;

/// <summary>Tests for #26: attempts are graded per question type, weighted, when they finish.</summary>
[Collection(ApiCollection.Name)]
public sealed class GradingTests(DeceneaApiFactory factory)
{
    private static async Task AnswerAsync(TestScenario scenario, params (string Title, List<string> Choices, string Picked)[] picks)
    {
        var active = (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;
        var answers = picks.Select(p => new TestAnswerDto
        {
            QuestionId = active.Questions.Single(q => q.Title == p.Title).Id!,
            SerializedQuestionContent = TestScenario.Answer(p.Title, p.Choices, p.Picked)
        }).ToList();
        var saved = await scenario.Taker.Tests.UpsertTestAnswers(new UpsertAnswersRequest { TestId = scenario.Test.Id, Answers = answers });
        saved.IsError.ShouldBeFalse(string.Join(", ", saved.Messages.Values));
    }

    private Task<TestUser> AttemptAsync(TestScenario scenario) =>
        factory.QueryAsync(db => db.Set<TestUser>().AsNoTracking().Include(u => u.TestAnswers)
            .SingleAsync(u => u.TestId == scenario.Test.Id));

    [Fact]
    public async Task Submitting_grades_the_attempt_with_question_weights()
    {
        var scenario = await TestScenario.CreateAsync(factory, franceWeight: 3, italyWeight: 1);
        await AnswerAsync(scenario, ("Capital of France", ["Paris", "Lyon"], "Paris"), ("Capital of Italy", ["Rome", "Milan"], "Milan"));

        (await scenario.Taker.Tests.Submit(new SubmitTestRequest { TestId = scenario.Test.Id })).IsError.ShouldBeFalse();

        var attempt = await AttemptAsync(scenario);
        attempt.Score.ShouldBe(3);
        attempt.MaxScore.ShouldBe(4);
        attempt.GradedAt.ShouldNotBeNull();
        attempt.TestAnswers.Select(a => a.Score).ShouldBe([3.0, 0.0], ignoreOrder: true);
    }

    [Fact]
    public async Task Unanswered_questions_count_towards_the_maximum()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        await AnswerAsync(scenario, ("Capital of France", ["Paris", "Lyon"], "Paris"));

        await scenario.Taker.Tests.Submit(new SubmitTestRequest { TestId = scenario.Test.Id });

        var attempt = await AttemptAsync(scenario);
        attempt.Score.ShouldBe(1);
        attempt.MaxScore.ShouldBe(2);
    }

    [Fact]
    public async Task Expired_attempts_are_graded_in_the_background()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        await AnswerAsync(scenario, ("Capital of France", ["Paris", "Lyon"], "Paris"), ("Capital of Italy", ["Rome", "Milan"], "Rome"));
        await factory.SetAttemptEndTimeAsync(scenario.Test.Id, scenario.Taker.UserId, DateTime.UtcNow.AddMinutes(-5));

        var graded = await Eventually.GetAsync(() => AttemptAsync(scenario), a => a.GradedAt is not null, TimeSpan.FromSeconds(30));

        graded.Status.ShouldBe(AttemptStatus.Expired);
        graded.Score.ShouldBe(2);
    }

    [Fact]
    public async Task Weights_are_saved_and_returned_to_the_author()
    {
        var scenario = await TestScenario.CreateAsync(factory, franceWeight: 2.5);

        var test = (await scenario.Author.Tests.Get(new GetTestRequest { Id = scenario.Test.Id, IncludeQuestions = true })).Data!;

        test.Questions.Single(q => q.Title == "Capital of France").Weight.ShouldBe(2.5);
        test.Questions.Single(q => q.Title == "Capital of Italy").Weight.ShouldBeNull();
    }

    [Fact]
    public async Task Non_positive_weights_are_rejected()
    {
        var author = await ApiSession.CreateAsync(factory, UserRole.Member);

        var created = await author.Tests.Create(new CreateTestRequest
        {
            Title = "T",
            Description = "D",
            MinutesToComplete = 5,
            Questions = [TestScenario.SingleChoiceQuestion("Q", ["A", "B"], "A", weight: 0)]
        });

        created.Messages.Keys.ShouldContain("Questions[0].Weight");
    }
}
