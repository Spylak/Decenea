using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.DataTransferObjects.Question;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Requests.Answer;
using Decenea.Common.Requests.Question;
using Decenea.Common.Requests.Test;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Tests for #32: question pools and shuffling.</summary>
[Collection(ApiCollection.Name)]
public sealed class PoolTests(DeceneaApiFactory factory)
{
    private static readonly string[] Countries = ["Spain", "Greece", "Portugal"];

    private static async Task<List<QuestionDto>> AddBankQuestionsAsync(ApiSession author, string tag)
    {
        var created = await author.Questions.Create(new CreateQuestionsRequest
        {
            Questions = Countries.Select(c => TestScenario.SingleChoiceQuestion($"Capital of {c}", ["Yes", "No"], "Yes")).ToList()
        });
        created.IsError.ShouldBeFalse(string.Join(", ", created.Messages.Values));
        foreach (var question in created.Data!)
            (await author.Questions.SetTags(new SetQuestionTagsRequest { QuestionId = question.Id!, Tags = [tag] })).IsError.ShouldBeFalse();
        return created.Data;
    }

    private static async Task ConfigureAsync(TestScenario scenario, Action<UpdateTestRequest> change)
    {
        var test = (await scenario.Author.Tests.Get(new GetTestRequest { Id = scenario.Test.Id })).Data!;
        var request = new UpdateTestRequest
        {
            Id = test.Id,
            Title = test.Title,
            Description = test.Description,
            Version = test.Version!,
            MinutesToComplete = test.MinutesToComplete,
            ResultsVisibility = test.ResultsVisibility
        };
        change(request);
        var updated = await scenario.Author.Tests.Update(request);
        updated.IsError.ShouldBeFalse(string.Join(", ", updated.Messages.Values));
    }

    [Fact]
    public async Task Attempts_draw_from_pools_and_are_graded_with_the_pool_weight()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var bank = await AddBankQuestionsAsync(scenario.Author, "iberia");
        await ConfigureAsync(scenario, r => r.Pools = [new QuestionPoolDto { Tag = "iberia", DrawCount = 2, Weight = 4 }]);

        var active = (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;

        active.Questions.Count.ShouldBe(4);
        var drawn = active.Questions.Where(q => bank.Any(b => b.Id == q.Id)).ToList();
        drawn.Count.ShouldBe(2);
        drawn.ShouldAllBe(q => q.Weight == 4);

        var first = drawn[0];
        (await scenario.Taker.Tests.UpsertTestAnswers(new UpsertAnswersRequest
        {
            TestId = scenario.Test.Id,
            Answers = [new TestAnswerDto { QuestionId = first.Id!, SerializedQuestionContent = TestScenario.Answer(first.Title, ["Yes", "No"], "Yes") }]
        })).IsError.ShouldBeFalse();
        await scenario.Taker.Tests.Submit(new SubmitTestRequest { TestId = scenario.Test.Id });

        var result = (await scenario.Taker.Tests.GetResults(new GetResultsRequest { Id = scenario.Test.Id })).Data!;
        result.Score.ShouldBe(4);
        result.MaxScore.ShouldBe(10);
        (await scenario.Author.Tests.GetGradebook(new GetTestRequest { Id = scenario.Test.Id })).Data!.MaxScore.ShouldBe(10);
    }

    [Fact]
    public async Task Pool_settings_round_trip_and_are_validated()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        await ConfigureAsync(scenario, r =>
        {
            r.ShuffleQuestions = true;
            r.ShuffleOptions = true;
            r.Pools = [new QuestionPoolDto { Tag = " Iberia ", DrawCount = 3 }];
        });

        var test = (await scenario.Author.Tests.Get(new GetTestRequest { Id = scenario.Test.Id })).Data!;
        (test.ShuffleQuestions, test.ShuffleOptions).ShouldBe((true, true));
        test.Pools.ShouldHaveSingleItem().Tag.ShouldBe("iberia");

        var invalid = await scenario.Author.Tests.Update(new UpdateTestRequest
        {
            Id = test.Id,
            Title = test.Title,
            Description = test.Description,
            Version = test.Version!,
            MinutesToComplete = 5,
            Pools = [new QuestionPoolDto { Tag = "x", DrawCount = 0 }]
        });
        invalid.Messages.Keys.ShouldContain("Pools.DrawCount");
    }

    [Fact]
    public async Task Shuffled_options_keep_every_choice()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        await ConfigureAsync(scenario, r => r.ShuffleOptions = true);

        var active = (await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!;

        var france = active.Questions.Single(q => q.Title == "Capital of France");
        var choices = System.Text.Json.JsonSerializer.Deserialize<Common.DataTransferObjects.Question.QuestionTypes.MultipleChoiceSingle>(france.SerializedQuestionContent)!
            .SubQuestions.Single().Choices;
        choices.ShouldBe(["Paris", "Lyon"], ignoreOrder: true);
    }
}
