using System.Text.Json;
using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using ErrorOr;

namespace Decenea.Domain.Aggregates.QuestionAggregate;

/// <summary>
/// Typed access to question and answer content. Content is stored as jsonb; these are the models
/// for each <see cref="QuestionType"/>, shared with the web app.
/// </summary>
public static class QuestionContent
{
    private static readonly Dictionary<QuestionType, Type> ModelTypes = new()
    {
        [QuestionType.DragAndDrop] = typeof(DragAndDrop),
        [QuestionType.Dropdown] = typeof(Dropdown),
        [QuestionType.FillBlank] = typeof(FillBlank),
        [QuestionType.FillBlankDropdown] = typeof(FillBlankDropdown),
        [QuestionType.MultipleChoice] = typeof(MultipleChoice),
        [QuestionType.MultipleChoiceSingle] = typeof(MultipleChoiceSingle),
        [QuestionType.MultipleYesOrNo] = typeof(MultipleYesOrNo),
        [QuestionType.OrderingDragAndDrop] = typeof(OrderingDragAndDrop),
        [QuestionType.Ordering] = typeof(Ordering),
        [QuestionType.ShortAnswer] = typeof(ShortAnswer),
        [QuestionType.LongAnswer] = typeof(LongAnswer),
    };

    public static Type ModelType(QuestionType type) =>
        ModelTypes.TryGetValue(type, out var model)
            ? model
            : throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown question type.");

    public static Error Invalid(QuestionType type, string? detail = null) =>
        Error.Validation("Question.InvalidContent",
            $"The content is not a valid {type} question{(detail is null ? "." : $": {detail}")}");

    /// <summary>Parses content for <paramref name="type"/>; malformed JSON or the wrong shape is a validation error.</summary>
    public static ErrorOr<QuestionBase> Parse(QuestionType type, string? json)
    {
        if (!ModelTypes.TryGetValue(type, out var model))
            return Error.Validation("Question.UnknownType", $"Unknown question type {(int)type}.");

        if (string.IsNullOrWhiteSpace(json))
            return Invalid(type, "content is empty");

        try
        {
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return Invalid(type, "content must be a JSON object");

            return JsonSerializer.Deserialize(document.RootElement, model) is QuestionBase content
                ? content
                : Invalid(type);
        }
        catch (JsonException ex)
        {
            return Invalid(type, ex.Message);
        }
    }

    public static ErrorOr<T> Parse<T>(string? json) where T : QuestionBase, new()
    {
        var type = new T().QuestionType;
        var parsed = Parse(type, json);
        return parsed.IsError ? parsed.Errors : (T)parsed.Value;
    }

    /// <summary>
    /// Whether two contents are the same JSON, ignoring formatting and key order (jsonb normalizes both on save).
    /// </summary>
    public static bool SameJson(string? a, string? b)
    {
        if (a == b)
            return true;
        if (a is null || b is null)
            return false;

        try
        {
            return System.Text.Json.Nodes.JsonNode.DeepEquals(System.Text.Json.Nodes.JsonNode.Parse(a), System.Text.Json.Nodes.JsonNode.Parse(b));
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static string Serialize(QuestionBase content) =>
        JsonSerializer.Serialize(content, content.GetType());
}
