using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.Requests.Answer;
using Decenea.Common.Requests.Test;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class TestTakingFlowTests(DeceneaApiFactory factory)
{
    [Fact]
    public async Task Taker_can_open_an_assigned_test_and_submit_an_answer()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var taker = scenario.Taker;

        var active = await taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });
        active.IsError.ShouldBeFalse(string.Join(", ", active.Messages.Values));
        active.Data!.Questions.Count.ShouldBe(2);
        active.Data.TestAnswers.ShouldBeEmpty();
        active.Data.Questions
            .Select(q => TestScenario.PickedChoice(q.SerializedQuestionContent))
            .ShouldAllBe(picked => picked == string.Empty, "takers must not receive the correct answers");

        var question = active.Data.Questions.First();
        var content = TestScenario.Answer(question.Title, ["Paris", "Lyon"], "Lyon");
        var submitted = await taker.Tests.UpsertTestAnswers(new UpsertAnswersRequest
        {
            TestId = scenario.Test.Id,
            Answers = [new TestAnswerDto { QuestionId = question.Id!, SerializedQuestionContent = content }]
        });
        submitted.IsError.ShouldBeFalse(string.Join(", ", submitted.Messages.Values));

        var reloaded = await taker.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });
        var answer = reloaded.Data!.TestAnswers.ShouldHaveSingleItem();
        answer.QuestionId.ShouldBe(question.Id);
        TestScenario.PickedChoice(answer.SerializedQuestionContent).ShouldBe("Lyon");
    }

    [Fact]
    public async Task User_outside_the_group_cannot_open_the_test()
    {
        var scenario = await TestScenario.CreateAsync(factory);
        var outsider = await ApiSession.CreateAsync(factory);

        var active = await outsider.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });

        active.IsError.ShouldBeTrue();
        active.Data.ShouldBeNull();
    }
}
