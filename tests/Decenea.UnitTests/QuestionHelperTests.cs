using System.Text.Json;
using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using Decenea.Domain.Helpers;

namespace Decenea.UnitTests;

/// <summary>
/// SetUnAnsweredContent produces what takers see, so it must strip every answer.
/// </summary>
public sealed class QuestionHelperTests
{
    private static string Strip<T>(QuestionType type, T content) =>
        QuestionHelper.SetUnAnsweredContent(type, JsonSerializer.Serialize(content));

    private static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json)!;

    [Fact]
    public void MultipleChoiceSingle_clears_the_picked_choice()
    {
        var result = Read<MultipleChoiceSingle>(Strip(QuestionType.MultipleChoiceSingle, new MultipleChoiceSingle
        {
            SubQuestions = [new() { Text = "Q", Choices = ["A", "B"], Picked = "A" }]
        }));

        result.SubQuestions.ShouldHaveSingleItem().Picked.ShouldBeNullOrEmpty();
        result.SubQuestions[0].Choices.ShouldBe(["A", "B"]);
    }

    [Fact]
    public void MultipleChoice_unchecks_every_choice()
    {
        var result = Read<MultipleChoice>(Strip(QuestionType.MultipleChoice, new MultipleChoice
        {
            SubQuestions =
            [
                new() { Text = "Q", Choices = [new() { Text = "A", Checked = true }, new() { Text = "B", Checked = true }] }
            ]
        }));

        result.SubQuestions.SelectMany(s => s.Choices).ShouldAllBe(c => !c.Checked);
    }

    [Fact]
    public void MultipleYesOrNo_unchecks_every_sub_question()
    {
        var result = Read<MultipleYesOrNo>(Strip(QuestionType.MultipleYesOrNo, new MultipleYesOrNo
        {
            SubQuestions = [new() { Text = "Q1", Checked = true }, new() { Text = "Q2", Checked = true }]
        }));

        result.SubQuestions.ShouldAllBe(s => !s.Checked);
    }

    [Fact]
    public void Unknown_content_is_returned_unchanged()
    {
        QuestionHelper.SetUnAnsweredContent((QuestionType)999, "raw").ShouldBe("raw");
    }
}
