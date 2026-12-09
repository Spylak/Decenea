using System.Text.Json;
using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;

namespace Decenea.Domain.Helpers;

public static class QuestionHelper
{
    public static string SetUnAnsweredContent(QuestionType questionType, string serializedQuestionContent)
    {
        switch (questionType)
        {
            case QuestionType.FillBlank:
                var fillBlank = JsonSerializer.Deserialize<FillBlank>(serializedQuestionContent)!;
                foreach (var spaceOption in fillBlank.Options)
                {
                    spaceOption.Text = string.Empty;
                }
                return JsonSerializer.Serialize(fillBlank);
            case QuestionType.MultipleChoice:
                var multipleChoice = JsonSerializer.Deserialize<MultipleChoice>(serializedQuestionContent)!;
                foreach (var subQuestion in multipleChoice.SubQuestions)
                {
                    foreach (var choice in subQuestion.Choices)
                    {
                        choice.Checked = false;
                    }
                }
                return JsonSerializer.Serialize(multipleChoice);
            case QuestionType.FillBlankDropdown:
                var fillBlankDropdown = JsonSerializer.Deserialize<FillBlankDropdown>(serializedQuestionContent)!;
                foreach (var spaceOption in fillBlankDropdown.Options)
                {
                    foreach (var choice in spaceOption.Choices)
                    {
                        choice.Checked = false;
                    }
                }
                return JsonSerializer.Serialize(fillBlankDropdown);
            case QuestionType.MultipleChoiceSingle:
                var multipleChoiceSingle = JsonSerializer.Deserialize<MultipleChoiceSingle>(serializedQuestionContent)!;
                foreach (var subQuestion in multipleChoiceSingle.SubQuestions)
                {
                    subQuestion.Picked = string.Empty;
                }
                return JsonSerializer.Serialize(multipleChoiceSingle);
            case QuestionType.MultipleYesOrNo:
                var multipleYesOrNo = JsonSerializer.Deserialize<MultipleYesOrNo>(serializedQuestionContent)!;
                foreach (var subQuestion in multipleYesOrNo.SubQuestions)
                {
                    subQuestion.Checked = false;
                }
                return JsonSerializer.Serialize(multipleYesOrNo);
            case QuestionType.Dropdown:
                var dropdown = JsonSerializer.Deserialize<Dropdown>(serializedQuestionContent)!;
                foreach (var subQuestion in dropdown.SubQuestions)
                {
                    foreach (var choice in subQuestion.Choices)
                    {
                        choice.Checked = false;
                    }
                }
                return JsonSerializer.Serialize(dropdown);
            case QuestionType.Ordering:
                var ordering = JsonSerializer.Deserialize<Ordering>(serializedQuestionContent)!;
                ordering.Choices = ShuffleAwayFromAnswer(ordering.Choices, c => c.Order, c => c.Text, (c, order) => c.Order = order);
                foreach (var choice in ordering.Choices)
                {
                    choice.Active = false;
                }
                return JsonSerializer.Serialize(ordering);
            case QuestionType.DragAndDrop:
                var dragAndDrop = JsonSerializer.Deserialize<DragAndDrop>(serializedQuestionContent)!;
                foreach (var choice in dragAndDrop.Choices)
                {
                    choice.Selector = "0";
                }
                return JsonSerializer.Serialize(dragAndDrop);
            case QuestionType.OrderingDragAndDrop:
                var orderingDragAndDrop = JsonSerializer.Deserialize<OrderingDragAndDrop>(serializedQuestionContent)!;
                orderingDragAndDrop.Choices = ShuffleAwayFromAnswer(orderingDragAndDrop.Choices, c => c.Order, c => c.Name, (c, order) => c.Order = order);
                foreach (var choice in orderingDragAndDrop.Choices)
                {
                    choice.Selector = "0";
                }
                return JsonSerializer.Serialize(orderingDragAndDrop);
            case QuestionType.ShortAnswer:
                var shortAnswer = JsonSerializer.Deserialize<ShortAnswer>(serializedQuestionContent)!;
                shortAnswer.Answer = string.Empty;
                shortAnswer.AcceptedAnswers = [];
                shortAnswer.Rubric = null;
                return JsonSerializer.Serialize(shortAnswer);
            case QuestionType.LongAnswer:
                var longAnswer = JsonSerializer.Deserialize<LongAnswer>(serializedQuestionContent)!;
                longAnswer.Answer = string.Empty;
                longAnswer.Rubric = null;
                return JsonSerializer.Serialize(longAnswer);
            default:
                return serializedQuestionContent;
        }
    }

    /// <summary>
    /// For ordering questions the answer is the sequence itself, so takers get the choices shuffled and
    /// renumbered. The result never matches the correct sequence when at least two choices differ.
    /// </summary>
    private static List<T> ShuffleAwayFromAnswer<T>(List<T> items, Func<T, int> order, Func<T, string> key, Action<T, int> setOrder)
    {
        var correct = items.OrderBy(order).Select(key).ToList();
        var shuffled = items.ToArray();
        if (correct.Distinct().Count() >= 2)
        {
            do
            {
                Random.Shared.Shuffle(shuffled);
            } while (shuffled.Select(key).SequenceEqual(correct));
        }

        var firstOrder = items.Count == 0 ? 0 : items.Min(order);
        for (var i = 0; i < shuffled.Length; i++)
            setOrder(shuffled[i], firstOrder + i);

        return shuffled.ToList();
    }
}
