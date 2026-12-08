using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.DataTransferObjects.Question;
using Decenea.Common.Enums;
using Decenea.Common.Requests.Answer;
using Decenea.Common.Requests.Question;
using Decenea.Common.Requests.Test;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Tests for #31: question versions, tags, search and reuse.</summary>
[Collection(ApiCollection.Name)]
public sealed class QuestionBankTests(DeceneaApiFactory factory)
{
    private static async Task<QuestionDto> QuestionAsync(TestScenario scenario, string title) =>
        (await scenario.Author.Tests.Get(new GetTestRequest { Id = scenario.Test.Id, IncludeQuestions = true })).Data!
        .Questions.Single(q => q.Title == title);

    /// <summary>Changes the correct answer of "Capital of France" to Lyon through the test editor.</summary>
    private static async Task ChangeFranceAnswerToLyonAsync(TestScenario scenario)
    {
        var test = (await scenario.Author.Tests.Get(new GetTestRequest { Id = scenario.Test.Id, IncludeQuestions = true })).Data!;
        var questions = test.Questions.Select(q => new QuestionDto
        {
            Id = q.Id,
            Title = q.Title,
            Description = q.Description,
            QuestionType = q.QuestionType,
            SerializedQuestionContent = q.Title == "Capital of France"
                ? TestScenario.Answer("Capital of France", ["Paris", "Lyon"], "Lyon")
                : TestScenario.Answer("Capital of Italy", ["Rome", "Milan"], "Rome")
        }).ToList();

        var updated = await scenario.Author.Tests.Update(new UpdateTestRequest
        {
            Id = test.Id,
            Title = test.Title,
            Description = test.Description,
            Version = test.Version!,
            MinutesToComplete = test.MinutesToComplete,
            Questions = questions,
            ResultsVisibility = test.ResultsVisibility,
            ResultsReleaseAt = test.ResultsReleaseAt
        });
        updated.IsError.ShouldBeFalse(string.Join(", ", updated.Messages.Values));
    }

    private static async Task AnswerFranceAndSubmitAsync(TestScenario scenario, ApiSession taker, string picked)
    {
        var active = (await taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;
        var france = active.Questions.Single(q => q.Title == "Capital of France");
        (await taker.Tests.UpsertTestAnswers(new UpsertAnswersRequest
        {
            TestId = scenario.Test.Id,
            Answers = [new TestAnswerDto { QuestionId = france.Id!, SerializedQuestionContent = TestScenario.Answer("Capital of France", ["Paris", "Lyon"], picked) }]
        })).IsError.ShouldBeFalse();
        (await taker.Tests.Submit(new SubmitTestRequest { TestId = scenario.Test.Id })).IsError.ShouldBeFalse();
    }

    [Fact]
    public async Task Editing_a_question_does_not_change_past_results()
    {
        var scenario = await TestScenario.CreateAsync(factory, takers: 2, resultsVisibility: ResultsVisibility.WithCorrectAnswers);
        var (before, after) = (scenario.Takers[0], scenario.Takers[1]);
        await AnswerFranceAndSubmitAsync(scenario, before, "Paris");

        await ChangeFranceAnswerToLyonAsync(scenario);
        await AnswerFranceAndSubmitAsync(scenario, after, "Paris");

        var earlier = (await before.Tests.GetResults(new GetResultsRequest { Id = scenario.Test.Id })).Data!.Questions.Single(q => q.Title == "Capital of France");
        earlier.Score.ShouldBe(1, "graded against the version this taker was given");
        TestScenario.PickedChoice(earlier.CorrectAnswer!).ShouldBe("Paris");

        var later = (await after.Tests.GetResults(new GetResultsRequest { Id = scenario.Test.Id })).Data!.Questions.Single(q => q.Title == "Capital of France");
        later.Score.ShouldBe(0);
        TestScenario.PickedChoice(later.CorrectAnswer!).ShouldBe("Lyon");
    }

    [Fact]
    public async Task Each_edit_adds_a_version()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var france = await QuestionAsync(scenario, "Capital of France");
        france.VersionNumber.ShouldBe(1);

        await ChangeFranceAnswerToLyonAsync(scenario);

        var versions = (await scenario.Author.Questions.Versions(new GetQuestionRequest { QuestionId = france.Id! })).Data!;
        versions.Select(v => (v.Number, v.IsCurrent)).ShouldBe([(2, true), (1, false)]);
        (await QuestionAsync(scenario, "Capital of Italy")).VersionNumber.ShouldBe(1, "unchanged questions keep their version");
    }

    [Fact]
    public async Task The_bank_is_searchable_by_text_and_tags()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var other = await TestScenario.CreateAsync(factory);
        var france = await QuestionAsync(scenario, "Capital of France");
        var tagged = await scenario.Author.Questions.SetTags(new SetQuestionTagsRequest { QuestionId = france.Id!, Tags = [" Geography ", "europe", "geography"] });
        tagged.Data!.Tags.ShouldBe(["geography", "europe"]);

        var all = (await scenario.Author.Questions.Search(new QuestionBankRequest())).Data!;
        var byText = (await scenario.Author.Questions.Search(new QuestionBankRequest { Search = "italy" })).Data!;
        var byTag = (await scenario.Author.Questions.Search(new QuestionBankRequest { Tags = "europe,geography" })).Data!;

        all.Total.ShouldBe(2, "only this author's questions");
        all.Items.ShouldAllBe(q => q.Title.StartsWith("Capital of"));
        byText.Items.ShouldHaveSingleItem().Title.ShouldBe("Capital of Italy");
        byTag.Items.ShouldHaveSingleItem().Id.ShouldBe(france.Id);
        (await other.Author.Questions.Search(new QuestionBankRequest { Search = "france" })).Data!.Items
            .ShouldNotContain(q => q.Id == france.Id);
    }

    [Fact]
    public async Task Questions_can_be_reused_in_another_test_but_only_your_own()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var other = await TestScenario.CreateAsync(factory);
        var france = await QuestionAsync(scenario, "Capital of France");
        var second = (await scenario.Author.Tests.Create(new CreateTestRequest { Title = "Second", Description = "D", MinutesToComplete = 5 })).Data!;

        (await scenario.Author.Tests.AddQuestions(new AddTestQuestionsRequest { TestId = second.Id, QuestionIds = [france.Id!] })).IsError.ShouldBeFalse();
        (await scenario.Author.Tests.AddQuestions(new AddTestQuestionsRequest { TestId = second.Id, QuestionIds = [france.Id!] })).IsError.ShouldBeFalse("adding it again is a no-op");
        var reused = (await scenario.Author.Tests.Get(new GetTestRequest { Id = second.Id, IncludeQuestions = true })).Data!;
        reused.Questions.ShouldHaveSingleItem().Id.ShouldBe(france.Id);

        var theirs = (await other.Author.Tests.Get(new GetTestRequest { Id = other.Test.Id, IncludeQuestions = true })).Data!.Questions.First();
        (await scenario.Author.Tests.AddQuestions(new AddTestQuestionsRequest { TestId = second.Id, QuestionIds = [theirs.Id!] }))
            .Messages.Keys.ShouldContain("Question.NotFound");
    }

    [Fact]
    public async Task Deleting_archives_the_question_without_breaking_tests()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var france = await QuestionAsync(scenario, "Capital of France");

        (await scenario.Author.Questions.Delete(new DeleteQuestionsRequest { QuestionIds = [france.Id!] })).IsError.ShouldBeFalse();

        (await scenario.Author.Questions.Search(new QuestionBankRequest())).Data!.Items.ShouldNotContain(q => q.Id == france.Id);
        var active = (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;
        active.Questions.ShouldContain(q => q.Id == france.Id);
    }
}
