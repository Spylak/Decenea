using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.QuestionAggregate;

namespace Decenea.UnitTests;

public sealed class QuestionVersioningTests
{
    private const string KeyA = """{"SubQuestions":[{"Text":"Q","Picked":"A","Choices":["A","B"]}]}""";
    private const string KeyB = """{"SubQuestions":[{"Text":"Q","Picked":"B","Choices":["A","B"]}]}""";

    private static Question NewQuestion() => Question.Create("d", "t", "u", QuestionType.MultipleChoiceSingle, KeyA);

    [Fact]
    public void A_new_question_starts_at_version_one()
    {
        var question = NewQuestion();

        question.CurrentVersionNumber.ShouldBe(1);
        question.CurrentVersion!.SerializedAnsweredContent.ShouldBe(KeyA);
    }

    [Fact]
    public void Changing_the_answer_adds_a_version_and_keeps_the_old_one()
    {
        var question = NewQuestion();
        var first = question.CurrentVersion!;

        question.Update("d", "t", KeyB);

        question.CurrentVersionNumber.ShouldBe(2);
        question.Versions.Count.ShouldBe(2);
        first.SerializedAnsweredContent.ShouldBe(KeyA);
    }

    [Fact]
    public void Saving_the_same_content_in_another_format_is_not_an_edit()
    {
        var question = NewQuestion();
        // How jsonb hands it back: spaced, keys reordered.
        const string reformatted = """{"SubQuestions": [{"Choices": ["A", "B"], "Picked": "A", "Text": "Q"}]}""";

        question.Update("d", "t", reformatted);

        question.CurrentVersionNumber.ShouldBe(1);
        QuestionContent.SameJson(KeyA, reformatted).ShouldBeTrue();
        QuestionContent.SameJson(KeyA, KeyB).ShouldBeFalse();
    }

    [Fact]
    public void Versioning_refuses_to_run_without_the_current_version_loaded()
    {
        var loadedWithoutVersions = new Question
        {
            UserId = "u",
            Description = "d",
            Title = "t",
            QuestionType = QuestionType.MultipleChoiceSingle,
            SerializedUnAnsweredContent = KeyA,
            CurrentVersionNumber = 3
        };

        Should.Throw<InvalidOperationException>(() => loadedWithoutVersions.Snapshot());
    }

    [Fact]
    public void Tags_are_trimmed_lower_cased_and_deduplicated()
    {
        Question.NormalizeTags([" Maths ", "maths", "", "Algebra"]).ShouldBe(["maths", "algebra"]);
        Question.NormalizeTags(Enumerable.Range(0, 50).Select(i => $"t{i}")).Count.ShouldBe(Question.MaxTags);
    }
}
