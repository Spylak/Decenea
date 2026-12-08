using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.Enums;
using Decenea.Common.Requests.Answer;
using Decenea.Common.Requests.Test;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Tests for #28: taker results with visibility rules, and the author's gradebook and export.</summary>
[Collection(ApiCollection.Name)]
public sealed class ResultsTests(DeceneaApiFactory factory)
{
    private static async Task TakeAsync(TestScenario scenario, ApiSession taker, string franceAnswer, bool submit = true)
    {
        var active = (await taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;
        var france = active.Questions.Single(q => q.Title == "Capital of France").Id!;
        (await taker.Tests.UpsertTestAnswers(new UpsertAnswersRequest
        {
            TestId = scenario.Test.Id,
            Answers = [new TestAnswerDto { QuestionId = france, SerializedQuestionContent = TestScenario.Answer("Capital of France", ["Paris", "Lyon"], franceAnswer) }]
        })).IsError.ShouldBeFalse();
        if (submit)
            (await taker.Tests.Submit(new SubmitTestRequest { TestId = scenario.Test.Id })).IsError.ShouldBeFalse();
    }

    [Fact]
    public async Task Score_only_results_hide_the_correct_answers()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        await TakeAsync(scenario, scenario.Taker, "Paris");

        var result = (await scenario.Taker.Tests.GetResults(new GetResultsRequest { Id = scenario.Test.Id })).Data!;

        result.Released.ShouldBeTrue();
        result.Score.ShouldBe(1);
        result.MaxScore.ShouldBe(2);
        result.Percentage.ShouldBe(50);
        result.Questions.Count.ShouldBe(2);
        result.Questions.ShouldAllBe(q => q.CorrectAnswer == null);
        result.Questions.Single(q => q.Title == "Capital of Italy").YourAnswer.ShouldBeNull();
    }

    [Fact]
    public async Task Results_can_include_the_correct_answers()
    {
        var scenario = await TestScenario.CreateAsync(factory, resultsVisibility: ResultsVisibility.WithCorrectAnswers);
        await TakeAsync(scenario, scenario.Taker, "Lyon");

        var france = (await scenario.Taker.Tests.GetResults(new GetResultsRequest { Id = scenario.Test.Id })).Data!
            .Questions.Single(q => q.Title == "Capital of France");

        france.Score.ShouldBe(0);
        TestScenario.PickedChoice(france.YourAnswer!).ShouldBe("Lyon");
        TestScenario.PickedChoice(france.CorrectAnswer!).ShouldBe("Paris");
    }

    [Fact]
    public async Task Results_stay_hidden_until_the_release_time()
    {
        var releaseAt = DateTime.UtcNow.AddDays(1);
        var scenario = await TestScenario.CreateAsync(factory, resultsReleaseAt: releaseAt);
        await TakeAsync(scenario, scenario.Taker, "Paris");

        var result = (await scenario.Taker.Tests.GetResults(new GetResultsRequest { Id = scenario.Test.Id })).Data!;

        result.Released.ShouldBeFalse();
        result.ReleaseAt.ShouldNotBeNull().ShouldBe(releaseAt, TimeSpan.FromSeconds(1));
        result.Score.ShouldBeNull();
        result.Questions.ShouldBeEmpty();
    }

    [Fact]
    public async Task Attempts_in_progress_have_no_results_yet()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        await TakeAsync(scenario, scenario.Taker, "Paris", submit: false);

        var result = (await scenario.Taker.Tests.GetResults(new GetResultsRequest { Id = scenario.Test.Id })).Data!;

        result.Released.ShouldBeFalse();
        result.Status.ShouldBe(AttemptStatus.InProgress);
    }

    [Fact]
    public async Task The_gradebook_lists_every_member_with_their_scores()
    {
        var scenario = await TestScenario.CreateAsync(factory, takers: 2, franceWeight: 2);
        var (finished, absent) = (scenario.Takers[0], scenario.Takers[1]);
        await TakeAsync(scenario, finished, "Paris");

        var gradebook = (await scenario.Author.Tests.GetGradebook(new GetTestRequest { Id = scenario.Test.Id })).Data!;

        gradebook.MaxScore.ShouldBe(3);
        gradebook.Questions.Count.ShouldBe(2);
        var done = gradebook.Rows.Single(r => r.Email == finished.Email);
        done.Status.ShouldBe(AttemptStatus.Submitted);
        done.Score.ShouldBe(2);
        done.QuestionScores[gradebook.Questions.Single(q => q.Title == "Capital of France").QuestionId].ShouldBe(2);
        var missing = gradebook.Rows.Single(r => r.Email == absent.Email);
        missing.Status.ShouldBe(AttemptStatus.NotStarted);
        missing.Score.ShouldBeNull();
        gradebook.Rows.ShouldNotContain(r => r.Email == scenario.Author.Email, "the group owner is not a member");
    }

    [Fact]
    public async Task The_gradebook_can_be_exported_as_csv()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        await TakeAsync(scenario, scenario.Taker, "Paris");

        var response = await scenario.Author.Http.GetAsync($"api/tests/gradebook/export?Id={scenario.Test.Id}", TestContext.Current.CancellationToken);
        var csv = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        response.Content.Headers.ContentType!.MediaType.ShouldBe("text/csv");
        response.Content.Headers.ContentDisposition!.FileName!.Trim('"').ShouldBe($"gradebook-{scenario.Test.Id}.csv");
        var lines = csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        lines[0].ShouldStartWith("Email,Name,Status,Attempts,Attempt shown,Score,Max score,Percentage");
        lines.ShouldContain(l => l.StartsWith(scenario.Taker.Email) && l.Contains(",Submitted,1,1,1,2,50,"));
    }

    [Fact]
    public async Task Only_the_author_sees_the_gradebook()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var other = await ApiSession.CreateAsync(factory, UserRole.Member);

        (await other.Tests.GetGradebook(new GetTestRequest { Id = scenario.Test.Id })).Messages.Keys.ShouldContain("Gradebook.NotFound");
    }

    [Fact]
    public async Task Editing_a_test_saves_its_time_limit_and_results_settings()
    {
        var scenario = await TestScenario.CreateAsync(factory, minutesToComplete: 30);
        var current = (await scenario.Author.Tests.Get(new GetTestRequest { Id = scenario.Test.Id })).Data!;

        (await scenario.Author.Tests.Update(new UpdateTestRequest
        {
            Id = current.Id,
            Title = current.Title,
            Description = current.Description,
            Version = current.Version!,
            MinutesToComplete = 45,
            ResultsVisibility = ResultsVisibility.WithCorrectAnswers
        })).IsError.ShouldBeFalse();

        var updated = (await scenario.Author.Tests.Get(new GetTestRequest { Id = scenario.Test.Id })).Data!;
        updated.MinutesToComplete.ShouldBe(45);
        updated.ResultsVisibility.ShouldBe(ResultsVisibility.WithCorrectAnswers);
    }
}
