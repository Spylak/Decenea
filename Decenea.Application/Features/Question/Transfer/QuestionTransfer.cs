using System.Globalization;
using System.Text;
using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.QuestionAggregate;

namespace Decenea.Application.Features.Question.Transfer;

/// <summary>A question read from an import file, ready to create (content is the answer key).</summary>
public sealed record ImportedQuestion(QuestionType Type, string Title, string Text, QuestionBase Content, IReadOnlyList<string> Tags);

public sealed record TransferError(int Line, string Message);

/// <summary>
/// Converts between bank questions and portable formats. Supported: single and multiple choice, true/false,
/// short answer and essay (both formats), plus ordering in CSV. Questions with several sub-questions, or
/// other types, can't be expressed in these formats and are skipped on export.
/// </summary>
public static class QuestionTransfer
{
    public const string CsvHeader = "Type,Title,Question,Choices,Correct,Tags,Rubric";

    private static readonly Dictionary<string, QuestionType> CsvTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["single"] = QuestionType.MultipleChoiceSingle,
        ["multiple"] = QuestionType.MultipleChoice,
        ["truefalse"] = QuestionType.MultipleYesOrNo,
        ["short"] = QuestionType.ShortAnswer,
        ["essay"] = QuestionType.LongAnswer,
        ["ordering"] = QuestionType.Ordering
    };

    // ---------- building content ----------

    private static ImportedQuestion? Build(string type, string title, string text, IReadOnlyList<string> choices,
        IReadOnlyList<string> correct, IReadOnlyList<string> tags, string? rubric, int line, List<TransferError> errors)
    {
        if (!CsvTypes.TryGetValue(type.Trim(), out var questionType))
        {
            errors.Add(new(line, $"Unknown type '{type}'. Use one of: {string.Join(", ", CsvTypes.Keys)}."));
            return null;
        }
        if (string.IsNullOrWhiteSpace(text))
        {
            errors.Add(new(line, "The question text is empty."));
            return null;
        }

        bool InChoices(string answer) => choices.Contains(answer, StringComparer.OrdinalIgnoreCase);
        title = string.IsNullOrWhiteSpace(title) ? (text.Length > 80 ? text[..80] : text) : title.Trim();
        if (title.Length > 200)
            title = title[..200];

        var problem = questionType switch
        {
            QuestionType.MultipleChoiceSingle when choices.Count < 2 => "A single-choice question needs at least two choices.",
            QuestionType.MultipleChoiceSingle when correct.Count != 1 || !InChoices(correct[0]) => "Give exactly one correct answer, matching a choice.",
            QuestionType.MultipleChoice when choices.Count < 2 => "A multiple-choice question needs at least two choices.",
            QuestionType.MultipleChoice when correct.Count == 0 || !correct.All(InChoices) => "Give at least one correct answer, each matching a choice.",
            QuestionType.MultipleYesOrNo when correct.Count != 1 || ParseBool(correct[0]) is null => "Give 'true' or 'false' as the correct answer.",
            QuestionType.Ordering when choices.Count < 2 => "An ordering question needs at least two items, in the correct order.",
            _ => null
        };
        if (problem is not null)
        {
            errors.Add(new(line, problem));
            return null;
        }

        QuestionBase content = questionType switch
        {
            QuestionType.MultipleChoiceSingle => new MultipleChoiceSingle
            {
                SubQuestions = [new() { Text = text, Choices = choices.ToList(), Picked = choices.First(c => c.Equals(correct[0], StringComparison.OrdinalIgnoreCase)) }]
            },
            QuestionType.MultipleChoice => new MultipleChoice
            {
                SubQuestions =
                [
                    new()
                    {
                        Text = text,
                        Choices = choices.Select(c => new MultipleChoice.Choice { Text = c, Checked = correct.Contains(c, StringComparer.OrdinalIgnoreCase) }).ToList()
                    }
                ]
            },
            QuestionType.MultipleYesOrNo => new MultipleYesOrNo { SubQuestions = [new() { Text = text, Checked = ParseBool(correct[0])!.Value }] },
            QuestionType.ShortAnswer => new ShortAnswer { AcceptedAnswers = correct.ToList(), Rubric = NullIfEmpty(rubric) },
            QuestionType.LongAnswer => new LongAnswer { Rubric = NullIfEmpty(rubric) },
            _ => new Ordering { Choices = choices.Select((c, i) => new Ordering.Choice { Text = c, Order = i }).ToList() }
        };

        return new ImportedQuestion(questionType, title, text.Trim(), content, Domain.Aggregates.QuestionAggregate.Question.NormalizeTags(tags));
    }

    private static bool? ParseBool(string value) => value.Trim().ToLowerInvariant() switch
    {
        "true" or "t" or "yes" => true,
        "false" or "f" or "no" => false,
        _ => null
    };

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static List<string> SplitList(string? value) =>
        (value ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    // ---------- CSV ----------

    public static (List<ImportedQuestion> Questions, List<TransferError> Errors) ReadCsv(string csv)
    {
        var questions = new List<ImportedQuestion>();
        var errors = new List<TransferError>();
        var rows = ParseCsv(csv);
        if (rows.Count == 0)
        {
            errors.Add(new(1, "The file is empty."));
            return (questions, errors);
        }

        var header = rows[0].Fields.Select(h => h.Trim()).ToList();
        int Column(string name) => header.FindIndex(h => h.Equals(name, StringComparison.OrdinalIgnoreCase));
        var (type, title, question, choices, correct, tags, rubric) =
            (Column("Type"), Column("Title"), Column("Question"), Column("Choices"), Column("Correct"), Column("Tags"), Column("Rubric"));
        if (type < 0 || question < 0)
        {
            errors.Add(new(1, $"The header must include Type and Question columns: {CsvHeader}"));
            return (questions, errors);
        }

        foreach (var (line, fields) in rows.Skip(1))
        {
            if (fields.All(string.IsNullOrWhiteSpace))
                continue;

            string Field(int index) => index >= 0 && index < fields.Count ? fields[index] : string.Empty;
            var imported = Build(Field(type), Field(title), Field(question), SplitList(Field(choices)), SplitList(Field(correct)),
                Field(tags).Split(',', StringSplitOptions.RemoveEmptyEntries), Field(rubric), line, errors);
            if (imported is not null)
                questions.Add(imported);
        }

        return (questions, errors);
    }

    /// <summary>RFC 4180 rows with the line each starts on (quoted fields may span lines).</summary>
    private static List<(int Line, List<string> Fields)> ParseCsv(string text)
    {
        var rows = new List<(int, List<string>)>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var (inQuotes, line, rowStart) = (false, 1, 1);

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else if (c == '"') inQuotes = false;
                else { if (c == '\n') line++; field.Append(c); }
                continue;
            }

            switch (c)
            {
                case '"': inQuotes = true; break;
                case ',': fields.Add(field.ToString()); field.Clear(); break;
                case '\r': break;
                case '\n':
                    fields.Add(field.ToString()); field.Clear();
                    rows.Add((rowStart, fields)); fields = [];
                    line++; rowStart = line;
                    break;
                default: field.Append(c); break;
            }
        }

        if (field.Length > 0 || fields.Count > 0)
        {
            fields.Add(field.ToString());
            rows.Add((rowStart, fields));
        }

        if (rows.Count > 0 && rows[0].Item2.Count > 0)
            rows[0].Item2[0] = rows[0].Item2[0].TrimStart('﻿');
        return rows;
    }

    public static string WriteCsv(IEnumerable<Domain.Aggregates.QuestionAggregate.Question> questions, List<string> skipped)
    {
        var csv = new StringBuilder(CsvHeader).Append("\r\n");
        foreach (var question in questions)
        {
            var row = ToCsvRow(question);
            if (row is null)
                skipped.Add(question.Title);
            else
                csv.Append(string.Join(',', row.Select(EscapeCsv))).Append("\r\n");
        }

        return csv.ToString();
    }

    private static string[]? ToCsvRow(Domain.Aggregates.QuestionAggregate.Question question)
    {
        var key = KeyOf(question);
        var tags = string.Join(",", question.Tags);
        return key switch
        {
            MultipleChoiceSingle { SubQuestions: [var s] } =>
                ["single", question.Title, s.Text, string.Join("|", s.Choices), s.Picked ?? "", tags, ""],
            MultipleChoice { SubQuestions: [var s] } =>
                ["multiple", question.Title, s.Text ?? question.Description, string.Join("|", s.Choices.Select(c => c.Text)),
                    string.Join("|", s.Choices.Where(c => c.Checked).Select(c => c.Text)), tags, ""],
            MultipleYesOrNo { SubQuestions: [var s] } =>
                ["truefalse", question.Title, s.Text, "", s.Checked ? "true" : "false", tags, ""],
            ShortAnswer s => ["short", question.Title, question.Description, "", string.Join("|", s.AcceptedAnswers), tags, s.Rubric ?? ""],
            LongAnswer l => ["essay", question.Title, question.Description, "", "", tags, l.Rubric ?? ""],
            Ordering o => ["ordering", question.Title, question.Description, string.Join("|", o.Choices.OrderBy(c => c.Order).Select(c => c.Text)), "", tags, ""],
            _ => null
        };
    }

    private static QuestionBase? KeyOf(Domain.Aggregates.QuestionAggregate.Question question)
    {
        var key = question.CurrentVersion?.SerializedAnsweredContent ?? question.Answer?.SerializedAnsweredContent;
        var parsed = QuestionContent.Parse(question.QuestionType, key);
        return parsed.IsError ? null : parsed.Value;
    }

    private static string EscapeCsv(string value)
    {
        // Spreadsheets run cells starting with these as formulas.
        if (value.Length > 0 && "=+-@".Contains(value[0]))
            value = "'" + value;
        return value.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }

    // ---------- GIFT ----------

    public static (List<ImportedQuestion> Questions, List<TransferError> Errors) ReadGift(string gift, IReadOnlyList<string> tags)
    {
        var questions = new List<ImportedQuestion>();
        var errors = new List<TransferError>();

        foreach (var (line, block) in GiftBlocks(gift))
        {
            var title = string.Empty;
            var body = block;
            if (body.StartsWith("::"))
            {
                var end = IndexOfUnescaped(body, "::", 2);
                if (end < 0) { errors.Add(new(line, "The title isn't closed with '::'.")); continue; }
                title = Unescape(body[2..end]);
                body = body[(end + 2)..].TrimStart();
            }

            var open = IndexOfUnescaped(body, "{", 0);
            var close = open < 0 ? -1 : IndexOfUnescaped(body, "}", open + 1);
            if (open < 0 || close < 0) { errors.Add(new(line, "Each question needs an answer block in { }.")); continue; }

            var text = Unescape(StripFormat((body[..open] + " " + body[(close + 1)..]).Trim()));
            var answers = body[(open + 1)..close].Trim();
            var imported = ParseGiftAnswers(answers, title, text, tags, line, errors);
            if (imported is not null)
                questions.Add(imported);
        }

        return (questions, errors);
    }

    private static ImportedQuestion? ParseGiftAnswers(string answers, string title, string text, IReadOnlyList<string> tags, int line, List<TransferError> errors)
    {
        if (answers.Length == 0)
            return Build("essay", title, text, [], [], tags, null, line, errors);
        if (answers is "T" or "TRUE" or "F" or "FALSE")
            return Build("truefalse", title, text, [], [answers.StartsWith('T') ? "true" : "false"], tags, null, line, errors);

        var options = SplitGiftOptions(answers);
        if (options.All(o => o.Marker == '='))
            return Build("short", title, text, [], options.Select(o => o.Text).ToList(), tags, null, line, errors);

        var choices = options.Select(o => o.Text).ToList();
        var weighted = options.Where(o => o.Weight is not null).ToList();
        if (weighted.Count > 0)
            return Build("multiple", title, text, choices, options.Where(o => o.Weight > 0).Select(o => o.Text).ToList(), tags, null, line, errors);

        return Build("single", title, text, choices, options.Where(o => o.Marker == '=').Select(o => o.Text).ToList(), tags, null, line, errors);
    }

    private static List<(char Marker, string Text, double? Weight)> SplitGiftOptions(string answers)
    {
        var result = new List<(char, string, double?)>();
        var i = 0;
        while (i < answers.Length)
        {
            var c = answers[i];
            if (c is not ('=' or '~')) { i++; continue; }
            var next = i + 1;
            while (next < answers.Length && !((answers[next] is '=' or '~') && answers[next - 1] != '\\'))
                next++;

            var raw = answers[(i + 1)..next].Trim();
            var feedback = IndexOfUnescaped(raw, "#", 0);
            if (feedback >= 0)
                raw = raw[..feedback].Trim();

            double? weight = null;
            if (raw.StartsWith('%'))
            {
                var end = raw.IndexOf('%', 1);
                if (end > 0 && double.TryParse(raw[1..end], NumberStyles.Float, CultureInfo.InvariantCulture, out var w))
                {
                    weight = w;
                    raw = raw[(end + 1)..].Trim();
                }
            }

            result.Add((c, Unescape(raw), weight));
            i = next;
        }

        return result;
    }

    private static IEnumerable<(int Line, string Block)> GiftBlocks(string gift)
    {
        var lines = gift.Replace("\r\n", "\n").Split('\n');
        var block = new StringBuilder();
        var start = 0;
        for (var i = 0; i <= lines.Length; i++)
        {
            var line = i < lines.Length ? lines[i] : string.Empty;
            if (line.TrimStart().StartsWith("//") || line.TrimStart().StartsWith("$CATEGORY"))
                continue;
            if (string.IsNullOrWhiteSpace(line))
            {
                if (block.Length > 0)
                    yield return (start + 1, block.ToString().Trim());
                block.Clear();
                continue;
            }

            if (block.Length == 0)
                start = i;
            block.Append(line).Append('\n');
        }
    }

    private static int IndexOfUnescaped(string text, string value, int from)
    {
        for (var i = text.IndexOf(value, from, StringComparison.Ordinal); i >= 0; i = text.IndexOf(value, i + 1, StringComparison.Ordinal))
        {
            if (i == 0 || text[i - 1] != '\\')
                return i;
        }

        return -1;
    }

    private static string StripFormat(string text) =>
        text.StartsWith('[') && text.IndexOf(']') is var end and > 0 ? text[(end + 1)..] : text;

    private static string Unescape(string text) =>
        text.Replace("\\:", ":").Replace("\\~", "~").Replace("\\=", "=").Replace("\\#", "#").Replace("\\{", "{").Replace("\\}", "}").Trim();

    private static string EscapeGift(string text)
    {
        var sb = new StringBuilder();
        foreach (var c in text)
        {
            if (c is '~' or '=' or '#' or '{' or '}' or ':')
                sb.Append('\\');
            sb.Append(c);
        }

        return sb.ToString();
    }

    public static string WriteGift(IEnumerable<Domain.Aggregates.QuestionAggregate.Question> questions, List<string> skipped)
    {
        var gift = new StringBuilder();
        foreach (var question in questions)
        {
            var key = KeyOf(question);
            var (text, answers) = key switch
            {
                MultipleChoiceSingle { SubQuestions: [var s] } =>
                    (s.Text, string.Join(" ", s.Choices.Select(c => (c == s.Picked ? "=" : "~") + EscapeGift(c)))),
                MultipleChoice { SubQuestions: [var s] } when s.Choices.Any(c => c.Checked) => (s.Text ?? question.Description,
                    string.Join(" ", s.Choices.Select(c => c.Checked
                        ? $"~%{(100.0 / s.Choices.Count(x => x.Checked)).ToString("0.#####", CultureInfo.InvariantCulture)}%{EscapeGift(c.Text)}"
                        : $"~%-100%{EscapeGift(c.Text)}"))),
                MultipleYesOrNo { SubQuestions: [var s] } => (s.Text, s.Checked ? "TRUE" : "FALSE"),
                ShortAnswer s when s.AcceptedAnswers.Count > 0 => (question.Description, string.Join(" ", s.AcceptedAnswers.Select(a => "=" + EscapeGift(a)))),
                LongAnswer => (question.Description, string.Empty),
                _ => ((string?)null, (string?)null)
            };

            if (text is null)
            {
                skipped.Add(question.Title);
                continue;
            }

            gift.Append("::").Append(EscapeGift(question.Title)).Append("::").Append(EscapeGift(text))
                .Append(" {").Append(answers).Append("}\n\n");
        }

        return gift.ToString();
    }
}
