using Decenea.Application.Features.Question.Transfer;
using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.QuestionAggregate;

namespace Decenea.UnitTests;

public sealed class QuestionTransferTests
{
    private const string Csv = """
        Type,Title,Question,Choices,Correct,Tags,Rubric
        single,Planets,Largest planet?,Earth|Jupiter|Mars,Jupiter,"space, science",
        multiple,,Pick the primes,2|3|4,2|3,maths,
        truefalse,Sky,The sky is green,,false,,
        short,,"Capital of France, in one word",,Paris|Paname,,Accept spelling slips
        essay,Essay,"Explain ""gravity""
        in two lines",,,,Structure
        ordering,,Order these,first|second|third,,,
        """;

    [Fact]
    public void Csv_rows_become_questions_of_each_type()
    {
        var (questions, errors) = QuestionTransfer.ReadCsv(Csv);

        errors.ShouldBeEmpty();
        questions.Select(q => q.Type).ShouldBe([QuestionType.MultipleChoiceSingle, QuestionType.MultipleChoice, QuestionType.MultipleYesOrNo,
            QuestionType.ShortAnswer, QuestionType.LongAnswer, QuestionType.Ordering]);
        questions[0].Tags.ShouldBe(["space", "science"]);
        questions[1].Title.ShouldBe("Pick the primes");
        ((MultipleChoice)questions[1].Content).SubQuestions[0].Choices.Where(c => c.Checked).Select(c => c.Text).ShouldBe(["2", "3"]);
        ((MultipleYesOrNo)questions[2].Content).SubQuestions[0].Checked.ShouldBeFalse();
        ((ShortAnswer)questions[3].Content).AcceptedAnswers.ShouldBe(["Paris", "Paname"]);
        questions[4].Text.ShouldBe("Explain \"gravity\"\nin two lines");
        ((Ordering)questions[5].Content).Choices.OrderBy(c => c.Order).Select(c => c.Text).ShouldBe(["first", "second", "third"]);
    }

    [Fact]
    public void Csv_errors_report_the_line()
    {
        const string csv = "Type,Question,Choices,Correct\nsingle,Q,A|B,C\nweird,Q,,\nmultiple,Q,A,A\n";

        var (questions, errors) = QuestionTransfer.ReadCsv(csv);

        questions.ShouldBeEmpty();
        errors.Select(e => e.Line).ShouldBe([2, 3, 4]);
        errors[0].Message.ShouldContain("one correct answer");
        QuestionTransfer.ReadCsv("Title,Choices\nx,y").Errors.ShouldHaveSingleItem().Message.ShouldContain("Type and Question");
    }

    private const string Gift = """
        // A comment
        ::Planets::Which is the largest planet? {=Jupiter ~Earth ~Mars#Too small}

        ::Primes::Pick the primes {~%50%2 ~%50%3 ~%-100%4}

        The sky is green. {F}

        Capital of France? {=Paris =Paname}

        ::Essay::Explain gravity\: briefly. {}
        """;

    [Fact]
    public void Gift_questions_are_read()
    {
        var (questions, errors) = QuestionTransfer.ReadGift(Gift, []);

        errors.ShouldBeEmpty();
        questions.Select(q => q.Type).ShouldBe([QuestionType.MultipleChoiceSingle, QuestionType.MultipleChoice, QuestionType.MultipleYesOrNo,
            QuestionType.ShortAnswer, QuestionType.LongAnswer]);
        ((MultipleChoiceSingle)questions[0].Content).SubQuestions[0].Choices.ShouldBe(["Jupiter", "Earth", "Mars"]);
        ((MultipleChoice)questions[1].Content).SubQuestions[0].Choices.Where(c => c.Checked).Select(c => c.Text).ShouldBe(["2", "3"]);
        questions[4].Text.ShouldBe("Explain gravity: briefly.");
        QuestionTransfer.ReadGift("Broken question {=A ~B", []).Errors.ShouldHaveSingleItem().Line.ShouldBe(1);
    }

    private static List<Question> Create(IEnumerable<ImportedQuestion> imported) => imported.Select(q =>
    {
        var question = Question.Create(q.Text, q.Title, "author", q.Type, QuestionContent.Serialize(q.Content));
        question.SetTags(q.Tags);
        return question;
    }).ToList();

    [Fact]
    public void Exports_read_back_to_the_same_questions()
    {
        var originals = Create(QuestionTransfer.ReadCsv(Csv).Questions);

        var csv = QuestionTransfer.WriteCsv(originals, []);
        var gift = QuestionTransfer.WriteGift(originals, []);
        var fromCsv = Create(QuestionTransfer.ReadCsv(csv).Questions);
        var fromGift = QuestionTransfer.ReadGift(gift, []);

        fromCsv.Select(q => (q.QuestionType, q.Title, q.Answer!.SerializedAnsweredContent))
            .ShouldBe(originals.Select(q => (q.QuestionType, q.Title, q.Answer!.SerializedAnsweredContent)));
        fromGift.Errors.ShouldBeEmpty();
        fromGift.Questions.Count.ShouldBe(5, "GIFT has no ordering questions");
    }

    [Fact]
    public void Questions_the_format_cannot_express_are_skipped()
    {
        var twoParts = Question.Create("d", "Two parts", "a", QuestionType.MultipleChoiceSingle, QuestionContent.Serialize(new MultipleChoiceSingle
        {
            SubQuestions = [new() { Text = "1", Choices = ["a", "b"], Picked = "a" }, new() { Text = "2", Choices = ["a", "b"], Picked = "b" }]
        }));
        var skipped = new List<string>();

        QuestionTransfer.WriteCsv([twoParts], skipped).Trim().ShouldBe(QuestionTransfer.CsvHeader);

        skipped.ShouldBe(["Two parts"]);
    }
}
