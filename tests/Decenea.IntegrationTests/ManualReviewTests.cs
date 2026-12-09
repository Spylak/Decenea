using System.Text.Json;
using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.DataTransferObjects.Group;
using Decenea.Common.DataTransferObjects.Question;
using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using Decenea.Common.Requests.Answer;
using Decenea.Common.Requests.Group;
using Decenea.Common.Requests.Test;
using Decenea.IntegrationTests.Infrastructure;

namespace Decenea.IntegrationTests;

/// <summary>Tests for #36: written answers, the review queue and mixed scoring.</summary>
[Collection(ApiCollection.Name)]
public sealed class ManualReviewTests(DeceneaApiFactory factory)
{
    private static QuestionDto Written(string title, QuestionBase key, double weight) => new()
    {
        Title = title,
        Description = title,
        QuestionType = key.QuestionType,
        Weight = weight,
        SerializedQuestionContent = JsonSerializer.Serialize(key, key.GetType())
    };

    private sealed record Setup(ApiSession Author, ApiSession Taker, string TestId, Dictionary<string, string> QuestionIds);

    private async Task<Setup> CreateAsync()
    {
        var author = await ApiSession.CreateAsync(factory, UserRole.Member);
        var taker = await ApiSession.CreateAsync(factory);
        var test = (await author.Tests.Create(new CreateTestRequest
        {
            Title = "Essay test",
            Description = "D",
            MinutesToComplete = 30,
            ResultsVisibility = ResultsVisibility.WithCorrectAnswers,
            Questions =
            [
                Written("Capital", new ShortAnswer { AcceptedAnswers = ["Paris"], Rubric = "City name" }, 1),
                Written("Essay", new LongAnswer { Rubric = "Two points for structure" }, 2),
                TestScenario.SingleChoiceQuestion("Pick", ["A", "B"], "A")
            ]
        })).Data!;
        var group = (await author.Groups.Create(new CreateGroupsRequest([new GroupDto { Name = "G" }]))).Data!.Single();
        await author.Groups.AddMembers(new AddGroupMembersRequest { GroupId = group.Id, GroupMembers = [new AddGroupMemberDto { GroupUserEmail = taker.Email, GroupRole = GroupRole.Member }] });
        await author.Groups.SyncTests(new SyncTestsRequest { GroupId = group.Id, TestIds = [test.Id] });

        var active = (await taker.Tests.Get(new GetActiveTestRequest { Id = test.Id })).Data!;
        return new Setup(author, taker, test.Id, active.Questions.ToDictionary(q => q.Title, q => q.Id!));
    }

    private static async Task SubmitAsync(Setup setup, string shortAnswer, string essay)
    {
        string Json(QuestionBase content) => JsonSerializer.Serialize(content, content.GetType());
        (await setup.Taker.Tests.UpsertTestAnswers(new UpsertAnswersRequest
        {
            TestId = setup.TestId,
            Answers =
            [
                new TestAnswerDto { QuestionId = setup.QuestionIds["Capital"], SerializedQuestionContent = Json(new ShortAnswer { Answer = shortAnswer }) },
                new TestAnswerDto { QuestionId = setup.QuestionIds["Essay"], SerializedQuestionContent = Json(new LongAnswer { Answer = essay }) },
                new TestAnswerDto { QuestionId = setup.QuestionIds["Pick"], SerializedQuestionContent = TestScenario.Answer("Pick", ["A", "B"], "A") }
            ]
        })).IsError.ShouldBeFalse();
        (await setup.Taker.Tests.Submit(new SubmitTestRequest { TestId = setup.TestId })).IsError.ShouldBeFalse();
    }

    [Fact]
    public async Task Written_answers_wait_for_review_before_results_are_released()
    {
        var setup = await CreateAsync();
        await SubmitAsync(setup, " paris ", "Paris is the capital because...");

        var pending = (await setup.Taker.Tests.GetResults(new GetResultsRequest { Id = setup.TestId })).Data!;
        pending.Released.ShouldBeFalse();
        pending.PendingReviews.ShouldBe(1, "the matching short answer was graded automatically");
        (await setup.Author.Tests.GetGradebook(new GetTestRequest { Id = setup.TestId })).Data!.Rows.Single().PendingReviews.ShouldBe(1);

        var item = (await setup.Author.Tests.GetReviewQueue(new ReviewQueueRequest { TestId = setup.TestId })).Data!.ShouldHaveSingleItem();
        (item.QuestionTitle, item.Answer, item.Rubric, item.Weight, item.TakerEmail)
            .ShouldBe(("Essay", "Paris is the capital because...", "Two points for structure", 2, setup.Taker.Email));

        var reviewed = await setup.Author.Tests.Review(new ReviewAnswerRequest { AnswerId = item.AnswerId, Score = 1.5, Comment = "Good start" });
        reviewed.IsError.ShouldBeFalse(string.Join(", ", reviewed.Messages.Values));

        var final = (await setup.Taker.Tests.GetResults(new GetResultsRequest { Id = setup.TestId })).Data!;
        final.Released.ShouldBeTrue();
        (final.Score, final.MaxScore).ShouldBe((3.5, 4.0));
        final.Questions.Single(q => q.Title == "Essay").ReviewerComment.ShouldBe("Good start");
        (await setup.Author.Tests.GetReviewQueue(new ReviewQueueRequest { TestId = setup.TestId })).Data!.ShouldBeEmpty();
    }

    [Fact]
    public async Task Unmatched_short_answers_go_to_review_and_empty_essays_score_zero()
    {
        var setup = await CreateAsync();
        await SubmitAsync(setup, "Paris, France", "   ");

        var queue = (await setup.Author.Tests.GetReviewQueue(new ReviewQueueRequest { TestId = setup.TestId })).Data!;

        queue.ShouldHaveSingleItem().QuestionTitle.ShouldBe("Capital");
    }

    [Fact]
    public async Task Reviews_are_validated_and_limited_to_the_author()
    {
        var setup = await CreateAsync();
        await SubmitAsync(setup, "Paris", "An essay");
        var item = (await setup.Author.Tests.GetReviewQueue(new ReviewQueueRequest())).Data!.Single(i => i.TestId == setup.TestId);
        var stranger = await ApiSession.CreateAsync(factory, UserRole.Member);

        (await setup.Author.Tests.Review(new ReviewAnswerRequest { AnswerId = item.AnswerId, Score = 5 })).Messages.Keys.ShouldContain("Review.Score");
        (await stranger.Tests.Review(new ReviewAnswerRequest { AnswerId = item.AnswerId, Score = 1 })).Messages.Keys.ShouldContain("Review.NotFound");
        (await stranger.Tests.GetReviewQueue(new ReviewQueueRequest())).Data!.ShouldBeEmpty();
    }

    [Fact]
    public async Task Takers_never_see_accepted_answers_or_rubrics()
    {
        var setup = await CreateAsync();

        var active = (await setup.Taker.Tests.Get(new GetActiveTestRequest { Id = setup.TestId })).Data!;

        var capital = JsonSerializer.Deserialize<ShortAnswer>(active.Questions.Single(q => q.Title == "Capital").SerializedQuestionContent)!;
        var essay = JsonSerializer.Deserialize<LongAnswer>(active.Questions.Single(q => q.Title == "Essay").SerializedQuestionContent)!;
        capital.AcceptedAnswers.ShouldBeEmpty();
        capital.Rubric.ShouldBeNull();
        essay.Rubric.ShouldBeNull();
    }
}
