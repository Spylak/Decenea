using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.QuestionAggregate;
using Decenea.Domain.Aggregates.TestAggregate;
using Decenea.Domain.Aggregates.TestAggregate.Grading;

namespace Decenea.UnitTests;

public sealed class PaperComposerTests
{
    private static string Single(string picked, params string[] choices) => QuestionContent.Serialize(new MultipleChoiceSingle
    {
        SubQuestions = [new MultipleChoiceSingle.SubQuestion { Text = "Q", Choices = choices.ToList(), Picked = picked }]
    });

    private static Question NewQuestion(string title, params string[] tags)
    {
        var question = Question.Create(title, title, "author", QuestionType.MultipleChoiceSingle, Single("A", "A", "B", "C", "D"));
        question.SetTags(tags);
        return question;
    }

    private static Test TestWith(params Question[] fixedQuestions)
    {
        var test = Test.Create("T", "D", "author", 10, fixedQuestions.ToList());
        for (var i = 0; i < fixedQuestions.Length; i++)
            test.SetQuestionPlacement(fixedQuestions[i].Id, null, i);
        return test;
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<Question>> Candidates(string tag, params Question[] questions) =>
        new Dictionary<string, IReadOnlyList<Question>> { [tag] = questions };

    [Fact]
    public void Without_shuffling_the_test_order_is_kept()
    {
        var (a, b, c) = (NewQuestion("a"), NewQuestion("b"), NewQuestion("c"));

        var paper = PaperComposer.Compose(TestWith(a, b, c), new Dictionary<string, IReadOnlyList<Question>>(), new Random(1));

        paper.Select(p => p.Version.QuestionId).ShouldBe([a.Id, b.Id, c.Id]);
    }

    [Fact]
    public void Pools_draw_new_questions_up_to_what_is_available()
    {
        var fixedQuestion = NewQuestion("fixed", "europe");
        var pool = Enumerable.Range(0, 3).Select(i => NewQuestion($"p{i}", "europe")).ToArray();
        var test = TestWith(fixedQuestion);
        test.SetPools([("europe", 2, 5)]).IsError.ShouldBeFalse();

        var paper = PaperComposer.Compose(test, Candidates("europe", [fixedQuestion, .. pool]), new Random(7));

        paper.Count.ShouldBe(3);
        paper.Skip(1).Select(p => p.Version.QuestionId).ShouldBeSubsetOf(pool.Select(q => q.Id));
        paper.Skip(1).ShouldAllBe(p => p.Weight == 5);
        test.MaxScore().ShouldBe(11);

        test.SetPools([("europe", 10, null)]);
        PaperComposer.Compose(test, Candidates("europe", pool), new Random(7)).Count.ShouldBe(4, "only three more are available");
    }

    [Fact]
    public void Shuffling_questions_keeps_the_same_set()
    {
        var questions = Enumerable.Range(0, 8).Select(i => NewQuestion($"q{i}")).ToArray();
        var test = TestWith(questions);
        test.ShuffleQuestions = true;

        var orders = Enumerable.Range(0, 5)
            .Select(seed => PaperComposer.Compose(test, new Dictionary<string, IReadOnlyList<Question>>(), new Random(seed))
                .Select(p => p.Version.QuestionId).ToList())
            .ToList();

        orders.ShouldAllBe(o => o.Order().SequenceEqual(questions.Select(q => q.Id).Order()));
        orders.Select(o => string.Join(",", o)).Distinct().Count().ShouldBeGreaterThan(1);
    }

    [Fact]
    public void Shuffled_options_still_grade_correctly()
    {
        var question = NewQuestion("q");
        var shuffled = Enumerable.Range(0, 5)
            .Select(seed => OptionShuffler.Shuffle(QuestionType.MultipleChoiceSingle, question.SerializedUnAnsweredContent, new Random(seed)))
            .ToList();

        shuffled.Select(s => string.Join(",", QuestionContent.Parse<MultipleChoiceSingle>(s).Value.SubQuestions[0].Choices))
            .Distinct().Count().ShouldBeGreaterThan(1);
        foreach (var content in shuffled)
        {
            var parsed = QuestionContent.Parse<MultipleChoiceSingle>(content).Value;
            parsed.SubQuestions[0].Choices.Order().ShouldBe(["A", "B", "C", "D"]);
            parsed.SubQuestions[0].Picked = "A";
            AnswerGrader.Grade(QuestionType.MultipleChoiceSingle, question.CurrentVersion!.SerializedAnsweredContent,
                QuestionContent.Serialize(parsed)).ShouldBe(1);
        }
    }

    [Fact]
    public void Pool_settings_are_validated()
    {
        var test = TestWith();

        test.SetPools([("", 1, null), ("x", 0, null), ("y", 1, -1), ("Dup", 1, null), ("dup", 2, null)]).Errors.Select(e => e.Code)
            .ShouldBe(["Pools.Tag", "Pools.DrawCount", "Pools.Weight", "Pools.Duplicate"], ignoreOrder: true);
        test.SetPools([(" Europe ", 2, null)]).IsError.ShouldBeFalse();
        test.Pools.ShouldHaveSingleItem().Tag.ShouldBe("europe");
    }
}
