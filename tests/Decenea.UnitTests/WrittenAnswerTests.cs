using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.QuestionAggregate;
using Decenea.Domain.Aggregates.TestAggregate;
using Decenea.Domain.Aggregates.TestAggregate.Grading;

namespace Decenea.UnitTests;

public sealed class WrittenAnswerTests
{
    private static string Json(QuestionBase content) => QuestionContent.Serialize(content);

    [Theory]
    [InlineData(" PARIS ", 1.0)]
    [InlineData("Lyon", null)]
    [InlineData("", 0.0)]
    public void Short_answers_match_accepted_answers_or_need_review(string given, double? expected)
    {
        var key = Json(new ShortAnswer { AcceptedAnswers = ["Paris", "Paname"] });

        AnswerGrader.Evaluate(QuestionType.ShortAnswer, key, Json(new ShortAnswer { Answer = given })).ShouldBe(expected);
    }

    [Fact]
    public void Essays_need_review_unless_empty()
    {
        var key = Json(new LongAnswer());

        AnswerGrader.Evaluate(QuestionType.LongAnswer, key, Json(new LongAnswer { Answer = "Text" })).ShouldBeNull();
        AnswerGrader.Evaluate(QuestionType.LongAnswer, key, Json(new LongAnswer { Answer = " " })).ShouldBe(0);
    }

    [Fact]
    public void An_attempt_is_graded_once_the_last_review_is_in()
    {
        var essay = Question.Create("E", "E", "a", QuestionType.LongAnswer, Json(new LongAnswer { Rubric = "r" }));
        var attempt = TestUser.Start("u", "t", DateTime.UtcNow, 10);
        attempt.SetPaper([(essay.CurrentVersion!, 4, essay.SerializedUnAnsweredContent)]);
        var answer = new TestAnswer { TestUserId = attempt.Id, QuestionId = essay.Id, SerializedQuestionContent = Json(new LongAnswer { Answer = "Text" }) };
        attempt.TestAnswers.Add(answer);
        attempt.Submit(DateTime.UtcNow);

        attempt.Grade(DateTime.UtcNow);
        (attempt.IsGraded, attempt.PendingReviews, answer.Score).ShouldBe((false, 1, (double?)null));

        attempt.Review(answer.Id, 5, null, "a", DateTime.UtcNow).FirstError.Code.ShouldBe("Review.Score");
        attempt.Review(answer.Id, 3, " Nice ", "a", DateTime.UtcNow).IsError.ShouldBeFalse();

        (attempt.IsGraded, attempt.Score, answer.ReviewerComment).ShouldBe((true, 3.0, "Nice"));
    }

    [Fact]
    public void Taker_content_hides_accepted_answers_and_rubrics()
    {
        var question = Question.Create("S", "S", "a", QuestionType.ShortAnswer, Json(new ShortAnswer { AcceptedAnswers = ["x"], Rubric = "r", Answer = "x" }));

        var shown = QuestionContent.Parse<ShortAnswer>(question.SerializedUnAnsweredContent).Value;

        (shown.AcceptedAnswers.Count, shown.Rubric, shown.Answer).ShouldBe((0, (string?)null, ""));
    }
}
