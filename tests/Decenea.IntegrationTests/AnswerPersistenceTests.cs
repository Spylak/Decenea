using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.Requests.Answer;
using Decenea.Common.Requests.Test;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Regression tests for #1 (edits persisted) and #7 (answer id and version returned).</summary>
[Collection(ApiCollection.Name)]
public sealed class AnswerPersistenceTests(DeceneaApiFactory factory)
{
    private static readonly List<string> Choices = ["Paris", "Lyon"];

    private static async Task<(TestScenario Scenario, string QuestionId)> OpenTestAsync(DeceneaApiFactory factory)
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var active = await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });
        return (scenario, active.Data!.Questions.First().Id!);
    }

    private static Task<Common.Common.ApiResponseResult<List<TestAnswerDto>>> SubmitAsync(
        TestScenario scenario, string questionId, string picked, string? version = null) =>
        scenario.Taker.Tests.UpsertTestAnswers(new UpsertAnswersRequest
        {
            TestId = scenario.Test.Id,
            Answers =
            [
                new TestAnswerDto
                {
                    QuestionId = questionId,
                    Version = version,
                    SerializedQuestionContent = TestScenario.Answer("Q", Choices, picked)
                }
            ]
        });

    private static async Task<List<TestAnswerDto>> ReloadAnswersAsync(TestScenario scenario)
    {
        var active = await scenario.Taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });
        active.IsError.ShouldBeFalse(string.Join(", ", active.Messages.Values));
        return active.Data!.TestAnswers;
    }

    [Fact]
    public async Task Submit_edit_reload_returns_the_edited_answer()
    {
        var (scenario, questionId) = await OpenTestAsync(factory);

        (await SubmitAsync(scenario, questionId, "Lyon")).IsError.ShouldBeFalse();
        var edited = await SubmitAsync(scenario, questionId, "Paris");

        edited.IsError.ShouldBeFalse(string.Join(", ", edited.Messages.Values));
        var answer = (await ReloadAnswersAsync(scenario)).ShouldHaveSingleItem();
        TestScenario.PickedChoice(answer.SerializedQuestionContent).ShouldBe("Paris");
    }

    [Fact]
    public async Task Resubmitting_keeps_one_answer_per_question()
    {
        var (scenario, questionId) = await OpenTestAsync(factory);

        for (var i = 0; i < 3; i++)
            (await SubmitAsync(scenario, questionId, i % 2 == 0 ? "Lyon" : "Paris")).IsError.ShouldBeFalse();

        var answer = (await ReloadAnswersAsync(scenario)).ShouldHaveSingleItem();
        TestScenario.PickedChoice(answer.SerializedQuestionContent).ShouldBe("Lyon");
    }

    [Fact]
    public async Task Edit_with_a_stale_version_is_rejected_and_keeps_the_stored_answer()
    {
        var (scenario, questionId) = await OpenTestAsync(factory);
        (await SubmitAsync(scenario, questionId, "Lyon")).IsError.ShouldBeFalse();

        var stale = await SubmitAsync(scenario, questionId, "Paris", version: "stale000");

        stale.IsError.ShouldBeTrue();
        var answer = (await ReloadAnswersAsync(scenario)).ShouldHaveSingleItem();
        TestScenario.PickedChoice(answer.SerializedQuestionContent).ShouldBe("Lyon");
    }

    [Fact]
    public async Task Upsert_returns_the_answer_id_and_current_version()
    {
        var (scenario, questionId) = await OpenTestAsync(factory);

        var first = (await SubmitAsync(scenario, questionId, "Lyon")).Data!.ShouldHaveSingleItem();
        var stored = (await ReloadAnswersAsync(scenario)).ShouldHaveSingleItem();

        first.Id.ShouldNotBe(questionId);
        first.Id.ShouldBe(stored.Id);
        first.Version.ShouldNotBeNullOrEmpty();
        first.Version.ShouldBe(stored.Version);
    }

    [Fact]
    public async Task The_returned_version_can_be_used_for_the_next_edit()
    {
        var (scenario, questionId) = await OpenTestAsync(factory);
        var first = (await SubmitAsync(scenario, questionId, "Lyon")).Data!.Single();

        var second = await SubmitAsync(scenario, questionId, "Paris", first.Version);

        second.IsError.ShouldBeFalse(string.Join(", ", second.Messages.Values));
        var updated = second.Data!.ShouldHaveSingleItem();
        updated.Id.ShouldBe(first.Id);
        updated.Version.ShouldNotBe(first.Version);
    }
}
