using System.Globalization;
using System.Text;
using Decenea.Common.DataTransferObjects.Test;

namespace Decenea.Application.Features.Test.Results;

/// <summary>Writes the gradebook as RFC 4180 CSV that opens directly in Excel.</summary>
public static class GradebookCsv
{
    public static string Write(GradebookDto gradebook)
    {
        var csv = new StringBuilder();
        var header = new List<string> { "Email", "Name", "Status", "Attempts", "Attempt shown", "Score", "Max score", "Percentage", "Finished (UTC)" };
        header.AddRange(gradebook.Questions.Select(q => $"{q.Title} ({Number(q.Weight)})"));
        AppendRow(csv, header);

        foreach (var row in gradebook.Rows)
        {
            var cells = new List<string>
            {
                row.Email,
                row.Name ?? string.Empty,
                row.Status.ToString(),
                row.AttemptsUsed.ToString(CultureInfo.InvariantCulture),
                row.AttemptNumber?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                Number(row.Score),
                Number(gradebook.MaxScore),
                Number(row.Percentage),
                row.FinishedAt?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) ?? string.Empty
            };
            cells.AddRange(gradebook.Questions.Select(q => Number(row.QuestionScores.GetValueOrDefault(q.QuestionId))));
            AppendRow(csv, cells);
        }

        return csv.ToString();
    }

    private static string Number(double? value) => value?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;

    private static void AppendRow(StringBuilder csv, IEnumerable<string> cells) =>
        csv.Append(string.Join(',', cells.Select(Escape))).Append("\r\n");

    private static string Escape(string value)
    {
        // Spreadsheets run cells starting with these as formulas; names and titles are user input.
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]) && !double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
            value = "'" + value;

        return value.IndexOfAny([',', '"', '\r', '\n']) >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }
}
