using System.Text.Json;
using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using Decenea.Domain.Helpers;

namespace Decenea.UnitTests;

/// <summary>Regression tests for #48: ordering questions must not reveal the correct order to takers.</summary>
public sealed class OrderingAnswerLeakTests
{
    private static readonly string[] Steps = ["Evaporation", "Condensation", "Precipitation", "Collection"];

    private static Ordering OrderingAnswer() => new()
    {
        Choices = Steps.Select((text, i) => new Ordering.Choice { Text = text, Order = i, Active = true }).ToList()
    };

    private static OrderingDragAndDrop DragAndDropAnswer() => new()
    {
        Choices = Steps.Select((name, i) => new OrderingDragAndDrop.DropItem(i + 1) { Name = name, Selector = "1" }).ToList()
    };

    [Fact]
    public void Ordering_choices_are_never_shown_in_the_correct_order()
    {
        var answer = JsonSerializer.Serialize(OrderingAnswer());

        for (var run = 0; run < 200; run++)
        {
            var shown = JsonSerializer.Deserialize<Ordering>(QuestionHelper.SetUnAnsweredContent(QuestionType.Ordering, answer))!;

            shown.Choices.OrderBy(c => c.Order).Select(c => c.Text).ShouldNotBe(Steps);
            shown.Choices.Select(c => c.Text).ShouldNotBe(Steps);
            shown.Choices.Select(c => c.Text).ShouldBe(Steps, ignoreOrder: true);
            shown.Choices.Select(c => c.Order).ShouldBe([0, 1, 2, 3]);
            shown.Choices.ShouldAllBe(c => !c.Active);
        }
    }

    [Fact]
    public void Drag_and_drop_ordering_items_are_never_shown_in_the_correct_order()
    {
        var answer = JsonSerializer.Serialize(DragAndDropAnswer());

        for (var run = 0; run < 200; run++)
        {
            var shown = JsonSerializer.Deserialize<OrderingDragAndDrop>(
                QuestionHelper.SetUnAnsweredContent(QuestionType.OrderingDragAndDrop, answer))!;

            shown.Choices.OrderBy(c => c.Order).Select(c => c.Name).ShouldNotBe(Steps);
            shown.Choices.Select(c => c.Name).ShouldBe(Steps, ignoreOrder: true);
            shown.Choices.Select(c => c.Order).ShouldBe([1, 2, 3, 4]);
            shown.Choices.ShouldAllBe(c => c.Selector == "0");
        }
    }

    [Fact]
    public void A_single_choice_is_returned_as_is()
    {
        var answer = JsonSerializer.Serialize(new Ordering { Choices = [new Ordering.Choice { Text = "Only", Order = 0 }] });

        var shown = JsonSerializer.Deserialize<Ordering>(QuestionHelper.SetUnAnsweredContent(QuestionType.Ordering, answer))!;

        shown.Choices.ShouldHaveSingleItem().Text.ShouldBe("Only");
    }
}
