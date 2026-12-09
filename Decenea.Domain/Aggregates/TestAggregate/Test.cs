using ErrorOr;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.QuestionAggregate;
using Decenea.Domain.Aggregates.UserAggregate;
using Decenea.Domain.Common;
using Decenea.Domain.Helpers;

namespace Decenea.Domain.Aggregates.TestAggregate;

public class Test : AuditableAggregateRoot
{
    public required string UserId { get; set; }
    public User? User { get; set; }
    private List<TestQuestion> _testQuestions = new();
    public IReadOnlyCollection<TestQuestion> TestQuestions => _testQuestions.AsReadOnly();

    private List<TestUser> _testUsers = new();
    public IReadOnlyCollection<TestUser> TestUsers => _testUsers.AsReadOnly();

    private List<TestGroup> _testGroups = new();
    public IReadOnlyCollection<TestGroup> TestGroups => _testGroups.AsReadOnly();

    private List<TestPool> _pools = [];
    public IReadOnlyCollection<TestPool> Pools => _pools.AsReadOnly();

    /// <summary>Each attempt gets the questions in a random order.</summary>
    public bool ShuffleQuestions { get; set; }

    /// <summary>Each attempt gets each question's choices in a random order.</summary>
    public bool ShuffleOptions { get; set; }

    /// <summary>Replaces the pools; each draws from the author's questions with its tag.</summary>
    public ErrorOr<Success> SetPools(IEnumerable<(string Tag, int DrawCount, double? Weight)> pools)
    {
        var normalized = pools
            .Select(p => (Tag: Question.NormalizeTags([p.Tag]).FirstOrDefault(), p.DrawCount, p.Weight))
            .ToList();

        var errors = new List<Error>();
        if (normalized.Any(p => p.Tag is null))
            errors.Add(Error.Validation("Pools.Tag", "Every pool needs a tag."));
        if (normalized.Any(p => p.DrawCount is < 1 or > TestPool.MaxDrawCount))
            errors.Add(Error.Validation("Pools.DrawCount", $"A pool draws between 1 and {TestPool.MaxDrawCount} questions."));
        if (normalized.Any(p => p.Weight is <= 0))
            errors.Add(Error.Validation("Pools.Weight", "A pool's weight must be greater than zero."));
        if (normalized.Where(p => p.Tag is not null).GroupBy(p => p.Tag).Any(g => g.Count() > 1))
            errors.Add(Error.Validation("Pools.Duplicate", "Each tag can have only one pool."));
        if (errors.Count > 0)
            return errors;

        _pools = normalized.Select(p => new TestPool { TestId = Id, Tag = p.Tag!, DrawCount = p.DrawCount, Weight = p.Weight }).ToList();
        return Result.Success;
    }

    /// <summary>The most an attempt can score: the fixed questions plus every pool's draw.</summary>
    public double MaxScore() =>
        _testQuestions.Sum(tq => tq.Weight ?? TestQuestion.DefaultWeight) + _pools.Sum(p => p.DrawCount * p.EffectiveWeight);

    public required string Title { get; set; }
    public required string Description { get; set; }
    public required int MinutesToComplete { get; set; }

    public ResultsVisibility ResultsVisibility { get; set; }

    /// <summary>When takers can see results; null means as soon as their attempt is graded.</summary>
    public DateTime? ResultsReleaseAt { get; set; }

    public bool ResultsReleasedAt(DateTime nowUtc) => ResultsReleaseAt is not { } release || release <= nowUtc;
    public static Test Create(
        string title,
        string descripton,
        string userId,
        int minutesToComplete,
        List<Question>? testQuestions = null,
        List<TestUser>? testUsers = null)
    {
        var test = new Test
        {
            Title = title,
            UserId = userId,
            Description = descripton,
            MinutesToComplete = minutesToComplete
        };

        if (testQuestions is not null)
        {
            test._testQuestions = testQuestions.Select(i => new TestQuestion()
            {
                Question = i,
                QuestionId = i.Id,
                Test = test,
                TestId = test.Id
            }).ToList();
        }

        if (testUsers is not null)
        {
            test._testUsers = testUsers;
        }

        return test;
    }

    public static Test Update(Test test, string title, string descripton,
        List<Question>? questions = null, int? minutesToComplete = null)
    {
        test.Title = title;
        test.Description = descripton;
        if (minutesToComplete is not null)
            test.MinutesToComplete = minutesToComplete.Value;

        if (questions != null)
        {
            test.SyncQuestions(questions);
        }

        return test;
    }

    /// <summary>Sets how much a question counts and where it appears; unknown questions are ignored.</summary>
    public void SetQuestionPlacement(string questionId, double? weight, int? order)
    {
        var testQuestion = _testQuestions.FirstOrDefault(tq => tq.QuestionId == questionId);
        if (testQuestion is null)
            return;

        testQuestion.Weight = weight;
        testQuestion.Order = order;
    }

    /// <summary>
    /// The questions a new attempt gets: each question's current version, in the test's order, with its weight.
    /// Requires the test questions loaded with their questions and current versions.
    /// </summary>
    public IEnumerable<(QuestionVersion Version, double Weight, string Content)> PaperFor() =>
        _testQuestions
            .Where(tq => tq.Question is not null)
            .OrderBy(tq => tq.Order ?? int.MaxValue)
            .Select(tq =>
            {
                var version = tq.Question!.CurrentVersion ?? tq.Question.Snapshot();
                return (version, tq.Weight ?? TestQuestion.DefaultWeight, version.SerializedUnAnsweredContent);
            });

    /// <summary>
    /// A copy with the same settings and the same questions (shared, not cloned), weights and order.
    /// Group assignments and attempts are not copied.
    /// </summary>
    public Test Duplicate()
    {
        var copy = new Test
        {
            UserId = UserId,
            Title = $"{Title} (copy)",
            Description = Description,
            MinutesToComplete = MinutesToComplete,
            ResultsVisibility = ResultsVisibility,
            ResultsReleaseAt = ResultsReleaseAt,
            ShuffleQuestions = ShuffleQuestions,
            ShuffleOptions = ShuffleOptions
        };
        copy._pools = _pools.Select(p => new TestPool { TestId = copy.Id, Tag = p.Tag, DrawCount = p.DrawCount, Weight = p.Weight }).ToList();
        copy._testQuestions = _testQuestions.Select(tq => new TestQuestion
        {
            TestId = copy.Id,
            QuestionId = tq.QuestionId,
            Weight = tq.Weight,
            Order = tq.Order,
            SecondsToAnswer = tq.SecondsToAnswer
        }).ToList();
        return copy;
    }

    public void AddQuestion(string questionId)
    {
        _testQuestions.Add(new TestQuestion()
        {
            TestId = Id,
            QuestionId = questionId
        });
    }

    public void RemoveQuestion(string questionId)
    {
        _testQuestions = _testQuestions.Where(i => i.QuestionId != questionId).ToList();
    }

    public void SyncQuestions(List<Question> newQuestions)
    {
        var newQuestionIds = newQuestions
            .Select(q => q.Id)
            .ToHashSet();

        var currentQuestionIds = _testQuestions
            .Select(tq => tq.QuestionId)
            .ToHashSet();

        var questionsToRemove = _testQuestions
            .Where(tq => !newQuestionIds.Contains(tq.QuestionId))
            .ToList();

        var questionsToUpdate = _testQuestions
            .Where(tq => newQuestionIds.Contains(tq.QuestionId))
            .ToList();

        foreach (var questionToRemove in questionsToRemove)
        {
            _testQuestions.Remove(questionToRemove);
        }

        foreach (var questionToUpdate in questionsToUpdate)
        {
            var question = newQuestions
                .First(q => q.Id == questionToUpdate.QuestionId);
            questionToUpdate.Question?.Update(question.Description,
                question.Title,
                question.Answer?.SerializedAnsweredContent);
        }

        var questionsToAdd = newQuestions
            .Where(q => !currentQuestionIds.Contains(q.Id))
            .Select(q => new TestQuestion
            {
                TestId = Id,
                QuestionId = q.Id,
                Question = q,
                Test = this
            })
            .ToList();

        _testQuestions.AddRange(questionsToAdd);
    }

    /// <summary>Starts an attempt for <paramref name="userId"/>; the clock runs from <paramref name="startTimeUtc"/>.</summary>
    public static TestUser AddTestUserToTest(Test test, string userId, DateTime startTimeUtc,
        int attemptNumber = 1, DateTime? closesAtUtc = null,
        IEnumerable<(QuestionVersion Version, double Weight, string Content)>? paper = null)
    {
        var testUser = TestUser.Start(userId, test.Id, startTimeUtc, test.MinutesToComplete, attemptNumber, closesAtUtc);
        testUser.SetPaper(paper ?? test.PaperFor());
        test._testUsers.Add(testUser);
        return testUser;
    }

    public static void AddTestGroupToTest(Test test, string groupId)
    {
        var testGroupResult = TestGroup.Create(groupId, test.Id);
        test._testGroups.Add(testGroupResult);
    }

    public static void RemoveTestGroupFromTest(Test test, string groupId)
    {
        var index = test._testGroups.FindIndex(i => i.GroupId == groupId);
        if (index != -1)
        {
            test._testGroups.RemoveAt(index);
        }
    }

    public static void RemoveTestUserFromTest(Test test, string userId)
    {
        var index = test._testUsers.FindIndex(i => i.UserId == userId);
        if (index != -1)
        {
            test._testUsers.RemoveAt(index);
        }
    }
}