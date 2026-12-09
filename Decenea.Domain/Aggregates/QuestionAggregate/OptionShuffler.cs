using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;

namespace Decenea.Domain.Aggregates.QuestionAggregate;

/// <summary>
/// Shuffles the choices inside each sub-question of taker-facing content. Sub-question order is kept, since
/// answers to them are matched by position; choices are matched by text, so their order is free.
/// Ordering questions are already shuffled when each version is created.
/// </summary>
public static class OptionShuffler
{
    public static string Shuffle(QuestionType type, string content, Random random)
    {
        var parsed = QuestionContent.Parse(type, content);
        if (parsed.IsError)
            return content;

        switch (parsed.Value)
        {
            case MultipleChoiceSingle single:
                single.SubQuestions.ForEach(s => s.Choices = Shuffled(s.Choices, random));
                break;
            case MultipleChoice multiple:
                multiple.SubQuestions.ForEach(s => s.Choices = Shuffled(s.Choices, random));
                break;
            case Dropdown dropdown:
                dropdown.SubQuestions.ForEach(s => s.Choices = Shuffled(s.Choices ?? [], random));
                break;
            case FillBlankDropdown blanks:
                blanks.Options.ForEach(o => o.Choices = Shuffled(o.Choices, random));
                break;
            case DragAndDrop dragAndDrop:
                dragAndDrop.Choices = Shuffled(dragAndDrop.Choices, random);
                break;
            default:
                return content;
        }

        return QuestionContent.Serialize(parsed.Value);
    }

    public static List<T> Shuffled<T>(IEnumerable<T> items, Random random)
    {
        var array = items.ToArray();
        random.Shuffle(array);
        return array.ToList();
    }
}
