using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.QuestionAggregate;
using Decenea.Domain.Aggregates.TestAggregate;

namespace Decenea.UnitTests;

public sealed class TestSyncQuestionsTests
{
    private const string Content = """{"SubQuestions":[{"Text":"Q","Picked":"A","Choices":["A","B"]}]}""";

    private static Question NewQuestion(string title) =>
        Question.Create(title, title, "author", QuestionType.MultipleChoiceSingle, Content);

    [Fact]
    public void Removes_questions_missing_from_the_new_set_and_adds_new_ones()
    {
        var kept = NewQuestion("kept");
        var removed = NewQuestion("removed");
        var test = Test.Create("t", "d", "author", 10, [kept, removed]);
        var added = NewQuestion("added");

        test.SyncQuestions([kept, added]);

        test.TestQuestions.Select(tq => tq.QuestionId).ShouldBe([kept.Id, added.Id], ignoreOrder: true);
    }

    [Fact]
    public void Updates_existing_questions_in_place()
    {
        var question = NewQuestion("original");
        var test = Test.Create("t", "d", "author", 10, [question]);
        var edited = Question.Create("new description", "new title", "author", QuestionType.MultipleChoiceSingle, Content);
        var editedWithSameId = new Question
        {
            Id = question.Id,
            UserId = "author",
            Title = edited.Title,
            Description = edited.Description,
            QuestionType = edited.QuestionType,
            SerializedUnAnsweredContent = edited.SerializedUnAnsweredContent,
            Answer = edited.Answer
        };

        test.SyncQuestions([editedWithSameId]);

        var synced = test.TestQuestions.ShouldHaveSingleItem().Question.ShouldNotBeNull();
        synced.Title.ShouldBe("new title");
        synced.Description.ShouldBe("new description");
    }

    [Fact]
    public void Syncing_to_an_empty_set_removes_every_question()
    {
        var test = Test.Create("t", "d", "author", 10, [NewQuestion("a"), NewQuestion("b")]);

        test.SyncQuestions([]);

        test.TestQuestions.ShouldBeEmpty();
    }
}
