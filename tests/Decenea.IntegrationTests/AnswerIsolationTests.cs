using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.Requests.Answer;
using Decenea.Common.Requests.Test;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Regression tests for #2: a taker must only ever see their own answers.</summary>
[Collection(ApiCollection.Name)]
public sealed class AnswerIsolationTests(DeceneaApiFactory factory)
{
    [Fact]
    public async Task Takers_only_receive_their_own_answers()
    {
        var scenario = await TestScenario.CreateAsync(factory, takers: 2);
        var (alice, bob) = (scenario.Takers[0], scenario.Takers[1]);

        var aliceView = await alice.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });
        var bobView = await bob.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });
        var questionId = aliceView.Data!.Questions.First().Id!;

        await SubmitAsync(alice, scenario, questionId, "Lyon");
        await SubmitAsync(bob, scenario, questionId, "Paris");

        var aliceAnswers = (await alice.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!.TestAnswers;
        var bobAnswers = (await bob.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id })).Data!.TestAnswers;

        TestScenario.PickedChoice(aliceAnswers.ShouldHaveSingleItem().SerializedQuestionContent).ShouldBe("Lyon");
        TestScenario.PickedChoice(bobAnswers.ShouldHaveSingleItem().SerializedQuestionContent).ShouldBe("Paris");
        bobView.IsError.ShouldBeFalse();
    }

    [Fact]
    public async Task A_taker_who_has_not_answered_sees_no_answers()
    {
        var scenario = await TestScenario.CreateAsync(factory, takers: 2);
        var (alice, bob) = (scenario.Takers[0], scenario.Takers[1]);
        var aliceView = await alice.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });
        await SubmitAsync(alice, scenario, aliceView.Data!.Questions.First().Id!, "Lyon");

        var bobView = await bob.Tests.Get(new GetActiveTestRequest { Id = scenario.Test.Id });

        bobView.IsError.ShouldBeFalse(string.Join(", ", bobView.Messages.Values));
        bobView.Data!.TestAnswers.ShouldBeEmpty();
    }

    private static async Task SubmitAsync(ApiSession taker, TestScenario scenario, string questionId, string picked)
    {
        var result = await taker.Tests.UpsertTestAnswers(new UpsertAnswersRequest
        {
            TestId = scenario.Test.Id,
            Answers = [new TestAnswerDto { QuestionId = questionId, SerializedQuestionContent = TestScenario.Answer("Q", ["Paris", "Lyon"], picked) }]
        });
        result.IsError.ShouldBeFalse(string.Join(", ", result.Messages.Values));
    }
}
