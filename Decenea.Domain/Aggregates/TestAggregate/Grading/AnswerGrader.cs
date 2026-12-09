using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.QuestionAggregate;

namespace Decenea.Domain.Aggregates.TestAggregate.Grading;

/// <summary>
/// Compares a submission with the answer key and returns the fraction of credit, from 0 to 1.
/// Items are matched by their text, since question content has no stable ids.
/// </summary>
public static class AnswerGrader
{
    /// <summary>The fraction of credit, or null when a person has to review the answer.</summary>
    public static double? Evaluate(QuestionType type, string answerKey, string? submission)
    {
        switch (type)
        {
            case QuestionType.LongAnswer:
                return QuestionContent.Parse<LongAnswer>(submission) is { IsError: false } essay && !string.IsNullOrWhiteSpace(essay.Value.Answer)
                    ? null
                    : 0;
            case QuestionType.ShortAnswer:
                var key = QuestionContent.Parse<ShortAnswer>(answerKey);
                var given = QuestionContent.Parse<ShortAnswer>(submission);
                if (key.IsError || given.IsError || string.IsNullOrWhiteSpace(given.Value.Answer))
                    return 0;
                return key.Value.AcceptedAnswers.Any(a => Norm(a) == Norm(given.Value.Answer)) ? 1 : null;
            default:
                return Grade(type, answerKey, submission);
        }
    }

    /// <summary>The fraction of credit for auto-graded types; written answers that need review count as 0 here.</summary>
    public static double Grade(QuestionType type, string answerKey, string? submission)
    {
        if (type is QuestionType.ShortAnswer or QuestionType.LongAnswer)
            return Evaluate(type, answerKey, submission) ?? 0;

        var key = QuestionContent.Parse(type, answerKey);
        var submitted = QuestionContent.Parse(type, submission);
        if (key.IsError || submitted.IsError)
            return 0;

        var fraction = (key.Value, submitted.Value) switch
        {
            (MultipleChoiceSingle k, MultipleChoiceSingle s) => MultipleChoiceSingle(k, s),
            (MultipleChoice k, MultipleChoice s) => MultipleChoice(k, s),
            (MultipleYesOrNo k, MultipleYesOrNo s) => MultipleYesOrNo(k, s),
            (Dropdown k, Dropdown s) => Dropdown(k, s),
            (FillBlank k, FillBlank s) => FillBlank(k, s),
            (FillBlankDropdown k, FillBlankDropdown s) => FillBlankDropdown(k, s),
            (Ordering k, Ordering s) => Ordering(k, s),
            (OrderingDragAndDrop k, OrderingDragAndDrop s) => OrderingDragAndDrop(k, s),
            (DragAndDrop k, DragAndDrop s) => DragAndDrop(k, s),
            _ => 0
        };

        return Math.Clamp(fraction, 0, 1);
    }

    private static string Norm(string? text) => (text ?? string.Empty).Trim().ToUpperInvariant();

    /// <summary>Average of per-item scores; an empty key gives no credit to grade, so it counts as correct.</summary>
    private static double Average<T>(IReadOnlyCollection<T> keyItems, Func<T, int, double> score) =>
        keyItems.Count == 0 ? 1 : keyItems.Select(score).Average();

    private static T? At<T>(IReadOnlyList<T> items, int index) => index < items.Count ? items[index] : default;

    /// <summary>One point per sub-question whose pick matches.</summary>
    private static double MultipleChoiceSingle(MultipleChoiceSingle key, MultipleChoiceSingle submitted) =>
        Average(key.SubQuestions, (k, i) =>
            Norm(At(submitted.SubQuestions, i)?.Picked) == Norm(k.Picked) && !string.IsNullOrWhiteSpace(k.Picked) ? 1 : 0);

    /// <summary>Partial credit per sub-question: (right picks - wrong picks) / correct choices, never below 0.</summary>
    private static double MultipleChoice(MultipleChoice key, MultipleChoice submitted) =>
        Average(key.SubQuestions, (k, i) =>
        {
            var correct = k.Choices.Where(c => c.Checked).Select(c => Norm(c.Text)).ToHashSet();
            var picked = (At(submitted.SubQuestions, i)?.Choices ?? []).Where(c => c.Checked).Select(c => Norm(c.Text)).ToHashSet();
            if (correct.Count == 0)
                return picked.Count == 0 ? 1 : 0;

            var right = picked.Count(correct.Contains);
            var wrong = picked.Count - right;
            return Math.Max(0, right - wrong) / (double)correct.Count;
        });

    private static double MultipleYesOrNo(MultipleYesOrNo key, MultipleYesOrNo submitted) =>
        Average(key.SubQuestions, (k, i) => At(submitted.SubQuestions, i) is { } s && s.Checked == k.Checked ? 1 : 0);

    /// <summary>One point per dropdown whose selection matches.</summary>
    private static double Dropdown(Dropdown key, Dropdown submitted) =>
        Average(key.SubQuestions, (k, i) => SameChecked(
            (k.Choices ?? []).Where(c => c.Checked).Select(c => c.Text),
            (At(submitted.SubQuestions, i)?.Choices ?? []).Where(c => c.Checked).Select(c => c.Text)));

    private static double FillBlank(FillBlank key, FillBlank submitted)
    {
        var answers = submitted.Options.GroupBy(o => o.SpaceNo).ToDictionary(g => g.Key, g => Norm(g.First().Text));
        return Average(key.Options, (k, _) =>
            answers.TryGetValue(k.SpaceNo, out var given) && given == Norm(k.Text) && given.Length > 0 ? 1 : 0);
    }

    private static double FillBlankDropdown(FillBlankDropdown key, FillBlankDropdown submitted)
    {
        var answers = submitted.Options.GroupBy(o => o.SpaceNo).ToDictionary(g => g.Key, g => g.First());
        return Average(key.Options, (k, _) => answers.TryGetValue(k.SpaceNo, out var given)
            ? SameChecked(k.Choices.Where(c => c.Checked).Select(c => c.Text), given.Choices.Where(c => c.Checked).Select(c => c.Text))
            : 0);
    }

    /// <summary>Share of items placed at their correct position.</summary>
    private static double Ordering(Ordering key, Ordering submitted) =>
        PositionMatches(
            key.Choices.OrderBy(c => c.Order).Select(c => c.Text).ToList(),
            submitted.Choices.OrderBy(c => c.Order).Select(c => c.Text).ToList());

    /// <summary>Share of items placed in the answer zone at their correct position.</summary>
    private static double OrderingDragAndDrop(OrderingDragAndDrop key, OrderingDragAndDrop submitted)
    {
        static List<string> Placed(OrderingDragAndDrop content) => content.Choices
            .Where(c => c.Selector == content.AnswerZone.Identifier)
            .OrderBy(c => c.Order)
            .Select(c => c.Name)
            .ToList();

        // A key that never moved items to the answer zone lists them in order across all choices.
        var expected = Placed(key) is { Count: > 0 } placed ? placed : key.Choices.OrderBy(c => c.Order).Select(c => c.Name).ToList();
        return PositionMatches(expected, Placed(submitted));
    }

    /// <summary>Share of items dropped into the correct zone.</summary>
    private static double DragAndDrop(DragAndDrop key, DragAndDrop submitted)
    {
        var zones = submitted.Choices.GroupBy(c => Norm(c.Name)).ToDictionary(g => g.Key, g => g.First().Selector);
        return Average(key.Choices, (k, _) => zones.TryGetValue(Norm(k.Name), out var zone) && zone == k.Selector ? 1 : 0);
    }

    private static double SameChecked(IEnumerable<string?> expected, IEnumerable<string?> given)
    {
        var e = expected.Select(Norm).ToHashSet();
        return e.SetEquals(given.Select(Norm)) ? 1 : 0;
    }

    private static double PositionMatches(IReadOnlyList<string?> expected, IReadOnlyList<string?> given) =>
        expected.Count == 0 ? 1 : expected.Where((item, i) => i < given.Count && Norm(given[i]) == Norm(item)).Count() / (double)expected.Count;
}
