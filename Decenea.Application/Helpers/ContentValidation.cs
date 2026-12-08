using Decenea.Common.DataTransferObjects.Question;
using Decenea.Domain.Aggregates.QuestionAggregate;

namespace Decenea.Application.Helpers;

public static class ContentValidation
{
    /// <summary>Every question's content must match its type; returns all problems, keyed by position.</summary>
    public static List<Error> Validate(IEnumerable<QuestionDto>? questions)
    {
        var errors = new List<Error>();
        foreach (var (question, index) in (questions ?? []).Select((q, i) => (q, i)))
        {
            var parsed = QuestionContent.Parse(question.QuestionType, question.SerializedQuestionContent);
            if (parsed.IsError)
                errors.Add(Error.Validation($"Questions[{index}].Content", parsed.FirstError.Description));
            if (question.Weight is <= 0 or double.NaN)
                errors.Add(Error.Validation($"Questions[{index}].Weight", "A question's weight must be greater than zero."));
        }

        return errors;
    }
}
