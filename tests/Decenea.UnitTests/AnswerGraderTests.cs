using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.QuestionAggregate;
using Decenea.Domain.Aggregates.TestAggregate;
using Decenea.Domain.Aggregates.TestAggregate.Grading;

namespace Decenea.UnitTests;

public sealed class AnswerGraderTests
{
    private static double Grade(QuestionBase key, QuestionBase submission) =>
        AnswerGrader.Grade(key.QuestionType, QuestionContent.Serialize(key), QuestionContent.Serialize(submission));

    private static MultipleChoiceSingle Single(params string[] picks) => new()
    {
        SubQuestions = picks.Select(p => new MultipleChoiceSingle.SubQuestion { Text = "Q", Choices = ["A", "B"], Picked = p }).ToList()
    };

    [Fact]
    public void Single_choice_scores_each_sub_question()
    {
        Grade(Single("A", "B"), Single("A", "B")).ShouldBe(1);
        Grade(Single("A", "B"), Single("a ", "A")).ShouldBe(0.5);
        Grade(Single("A", "B"), Single("", "")).ShouldBe(0);
    }

    private static MultipleChoice Multi(params bool[] checks) => new()
    {
        SubQuestions =
        [
            new MultipleChoice.SubQuestion
            {
                Text = "Q",
                Choices = checks.Select((c, i) => new MultipleChoice.Choice { Text = ((char)('A' + i)).ToString(), Checked = c }).ToList()
            }
        ]
    };

    [Theory]
    [InlineData(new[] { true, true, false, false }, 1.0)]
    [InlineData(new[] { true, false, false, false }, 0.5)]
    [InlineData(new[] { true, true, true, false }, 0.5)]
    [InlineData(new[] { true, false, true, true }, 0.0)]
    [InlineData(new[] { false, false, false, false }, 0.0)]
    public void Multi_select_gives_partial_credit_and_penalises_wrong_picks(bool[] picks, double expected)
    {
        Grade(Multi(true, true, false, false), Multi(picks)).ShouldBe(expected);
    }

    private static Ordering Order(params string[] items) => new()
    {
        Choices = items.Select((t, i) => new Ordering.Choice { Text = t, Order = i }).ToList()
    };

    [Fact]
    public void Ordering_credits_items_in_the_correct_position()
    {
        Grade(Order("A", "B", "C", "D"), Order("A", "B", "C", "D")).ShouldBe(1);
        Grade(Order("A", "B", "C", "D"), Order("A", "B", "D", "C")).ShouldBe(0.5);
        Grade(Order("A", "B", "C", "D"), Order("D", "C", "B", "A")).ShouldBe(0);
    }

    [Fact]
    public void Ordering_drag_and_drop_only_counts_items_placed_in_the_answer_zone()
    {
        static OrderingDragAndDrop Placed(params (string Name, string Zone)[] items) => new()
        {
            Choices = items.Select((x, i) => new OrderingDragAndDrop.DropItem(i) { Name = x.Name, Selector = x.Zone }).ToList()
        };

        var key = Placed(("A", "1"), ("B", "1"), ("C", "1"));
        Grade(key, Placed(("A", "1"), ("B", "1"), ("C", "1"))).ShouldBe(1);
        Grade(key, Placed(("A", "1"), ("B", "0"), ("C", "0"))).ShouldBe(1 / 3.0, 1e-9);
    }

    [Fact]
    public void Fill_blank_compares_each_space_ignoring_case_and_spaces()
    {
        static FillBlank Blanks(params string[] texts) => new()
        {
            Options = texts.Select((t, i) => new FillBlank.SpaceOption { SpaceNo = i, Text = t }).ToList()
        };

        Grade(Blanks("Paris", "Rome"), Blanks(" paris", "ROME")).ShouldBe(1);
        Grade(Blanks("Paris", "Rome"), Blanks("Paris", "")).ShouldBe(0.5);
    }

    [Fact]
    public void Yes_or_no_and_drag_and_drop_score_each_item()
    {
        static MultipleYesOrNo YesNo(params bool[] values) => new()
        {
            SubQuestions = values.Select(v => new MultipleYesOrNo.SubQuestion { Text = "Q", Checked = v }).ToList()
        };
        Grade(YesNo(true, false), YesNo(true, true)).ShouldBe(0.5);

        static DragAndDrop Zones(params (string Name, string Zone)[] items) => new()
        {
            Choices = items.Select(x => new DragAndDrop.DropItem { Name = x.Name, Selector = x.Zone }).ToList()
        };
        Grade(Zones(("Cat", "1"), ("Oak", "2")), Zones(("Oak", "2"), ("Cat", "2"))).ShouldBe(0.5);
    }

    [Fact]
    public void Malformed_submissions_score_zero()
    {
        AnswerGrader.Grade(QuestionType.MultipleChoiceSingle, QuestionContent.Serialize(Single("A")), "not json").ShouldBe(0);
    }

    [Fact]
    public void Attempts_sum_weighted_scores_and_count_unanswered_questions()
    {
        static (TestQuestion, Question) Question(double? weight)
        {
            var question = Decenea.Domain.Aggregates.QuestionAggregate.Question.Create("Q", "Q", "author",
                QuestionType.MultipleChoiceSingle, QuestionContent.Serialize(Single("A")));
            return (new TestQuestion { TestId = "t", QuestionId = question.Id, Question = question, Weight = weight }, question);
        }

        var (heavy, heavyQuestion) = Question(3);
        var (light, lightQuestion) = Question(null);
        var (skipped, _) = Question(2);
        var attempt = TestUser.Start("u", "t", DateTime.UtcNow, 10);
        attempt.TestAnswers.Add(new TestAnswer { TestUserId = attempt.Id, QuestionId = heavyQuestion.Id, SerializedQuestionContent = QuestionContent.Serialize(Single("A")) });
        attempt.TestAnswers.Add(new TestAnswer { TestUserId = attempt.Id, QuestionId = lightQuestion.Id, SerializedQuestionContent = QuestionContent.Serialize(Single("B")) });
        attempt.Submit(DateTime.UtcNow);

        attempt.Grade([heavy, light, skipped], DateTime.UtcNow);

        attempt.Score.ShouldBe(3);
        attempt.MaxScore.ShouldBe(6);
        attempt.TestAnswers.Select(a => a.Score).ShouldBe([3.0, 0.0]);
        attempt.IsGraded.ShouldBeTrue();
    }

    [Fact]
    public void Open_attempts_cannot_be_graded()
    {
        Should.Throw<InvalidOperationException>(() => TestUser.Start("u", "t", DateTime.UtcNow, 10).Grade([], DateTime.UtcNow));
    }
}
