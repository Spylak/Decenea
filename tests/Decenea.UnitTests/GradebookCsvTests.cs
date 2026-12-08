using Decenea.Application.Features.Test.Results;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Enums;

namespace Decenea.UnitTests;

public sealed class GradebookCsvTests
{
    private static GradebookDto Gradebook(string name, string questionTitle = "Q1") => new()
    {
        TestId = "t",
        Title = "T",
        MaxScore = 2,
        Questions = [new GradebookQuestionDto { QuestionId = "q1", Title = questionTitle, Weight = 2 }],
        Rows =
        [
            new GradebookRowDto
            {
                Email = "a@b.test", Name = name, Status = AttemptStatus.Submitted, AttemptsUsed = 1, AttemptNumber = 1,
                Score = 1.5, Percentage = 75, QuestionScores = { ["q1"] = 1.5 }
            }
        ]
    };

    [Fact]
    public void Writes_a_header_and_one_row_per_member()
    {
        var lines = GradebookCsv.Write(Gradebook("Ann Lee")).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        lines.Length.ShouldBe(2);
        lines[0].ShouldEndWith(",Q1 (2)");
        lines[1].ShouldBe("a@b.test,Ann Lee,Submitted,1,1,1.5,2,75,,1.5");
    }

    [Fact]
    public void Quotes_commas_and_quotes()
    {
        GradebookCsv.Write(Gradebook("Lee, \"Ann\"")).ShouldContain("\"Lee, \"\"Ann\"\"\"");
    }

    [Theory]
    [InlineData("=HYPERLINK(\"x\")")]
    [InlineData("+cmd")]
    [InlineData("@SUM(A1)")]
    public void Neutralises_formulas_in_user_text(string name)
    {
        var row = GradebookCsv.Write(Gradebook(name)).Split("\r\n")[1];

        row.ShouldNotContain("," + name);
        row.ShouldContain("'" + name[0]);
    }
}
