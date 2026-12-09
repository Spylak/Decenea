using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.Enums;
using Decenea.Common.Requests.Test;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Tests for #35: duplicating a test and previewing it as a taker.</summary>
[Collection(ApiCollection.Name)]
public sealed class DuplicateAndPreviewTests(DeceneaApiFactory factory)
{
    [Fact]
    public async Task Duplicating_copies_settings_and_questions_but_not_assignments()
    {
        var scenario = await TestScenario.CreateAsync(factory, minutesToComplete: 25, franceWeight: 3,
            resultsVisibility: ResultsVisibility.WithCorrectAnswers);

        var copy = await scenario.Author.Tests.Duplicate(new DuplicateTestRequest { TestId = scenario.Test.Id });

        copy.IsError.ShouldBeFalse(string.Join(", ", copy.Messages.Values));
        var loaded = (await scenario.Author.Tests.Get(new GetTestRequest { Id = copy.Data!.Id, IncludeQuestions = true, IncludeGroups = true })).Data!;
        var original = (await scenario.Author.Tests.Get(new GetTestRequest { Id = scenario.Test.Id, IncludeQuestions = true })).Data!;
        loaded.Id.ShouldNotBe(scenario.Test.Id);
        loaded.Title.ShouldBe("Geography (copy)");
        (loaded.MinutesToComplete, loaded.ResultsVisibility).ShouldBe((25, ResultsVisibility.WithCorrectAnswers));
        loaded.Questions.Select(q => (q.Id, q.Weight)).ShouldBe(original.Questions.Select(q => (q.Id, q.Weight)), ignoreOrder: true);
        loaded.Groups.ShouldBeEmpty();
    }

    [Fact]
    public async Task Only_the_author_can_duplicate_or_preview()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var other = await ApiSession.CreateAsync(factory, UserRole.Member);

        (await other.Tests.Duplicate(new DuplicateTestRequest { TestId = scenario.Test.Id })).Messages.Keys.ShouldContain("Test.NotFound");
        (await other.Tests.Preview(new GetTestRequest { Id = scenario.Test.Id })).Messages.Keys.ShouldContain("Test.NotFound");
    }

    [Fact]
    public async Task Preview_shows_the_taker_view_and_records_nothing()
    {
        var scenario = await TestScenario.CreateAsync(factory, franceWeight: 2);

        var preview = (await scenario.Author.Tests.Preview(new GetTestRequest { Id = scenario.Test.Id })).Data!;

        preview.Questions.Count.ShouldBe(2);
        preview.Questions.Select(q => TestScenario.PickedChoice(q.SerializedQuestionContent)).ShouldAllBe(p => p == "", "no answers are shown");
        preview.Questions.Single(q => q.Title == "Capital of France").Weight.ShouldBe(2);

        var france = preview.Questions.Single(q => q.Title == "Capital of France").Id!;
        var check = await scenario.Author.Tests.CheckPreview(new CheckPreviewAnswersRequest
        {
            TestId = scenario.Test.Id,
            Answers = [new TestAnswerDto { QuestionId = france, SerializedQuestionContent = TestScenario.Answer("Capital of France", ["Paris", "Lyon"], "Paris") }]
        });

        check.Data!.Score.ShouldBe(2);
        check.Data.MaxScore.ShouldBe(3);
        (await factory.TestUsersAsync(scenario.Test.Id)).ShouldBeEmpty();
    }
}
