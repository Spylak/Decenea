using Decenea.Domain.Aggregates.QuestionAggregate;

namespace Decenea.Domain.Aggregates.TestAggregate;

/// <summary>
/// Builds a new attempt's paper: the test's own questions, then each pool's random draw (never repeating a
/// question already on the paper), optionally shuffled, with options optionally shuffled per question.
/// </summary>
public static class PaperComposer
{
    /// <param name="candidatesByTag">The author's current bank questions for each pool tag, with their current version loaded.</param>
    public static List<(QuestionVersion Version, double Weight, string Content)> Compose(
        Test test, IReadOnlyDictionary<string, IReadOnlyList<Question>> candidatesByTag, Random random)
    {
        var paper = test.PaperFor().ToList();
        var used = paper.Select(p => p.Version.QuestionId).ToHashSet();

        foreach (var pool in test.Pools)
        {
            var available = (candidatesByTag.GetValueOrDefault(pool.Tag) ?? [])
                .Where(q => q.ArchivedAt is null && !used.Contains(q.Id) && q.CurrentVersion is not null)
                .ToList();

            foreach (var question in OptionShuffler.Shuffled(available, random).Take(pool.DrawCount))
            {
                used.Add(question.Id);
                paper.Add((question.CurrentVersion!, pool.EffectiveWeight, question.CurrentVersion!.SerializedUnAnsweredContent));
            }
        }

        if (test.ShuffleQuestions)
            paper = OptionShuffler.Shuffled(paper, random);

        return test.ShuffleOptions
            ? paper.Select(p => (p.Version, p.Weight, OptionShuffler.Shuffle(p.Version.QuestionType, p.Content, random))).ToList()
            : paper;
    }
}
