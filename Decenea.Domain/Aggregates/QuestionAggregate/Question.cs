using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.TestAggregate;
using Decenea.Domain.Common;
using Decenea.Domain.Helpers;

namespace Decenea.Domain.Aggregates.QuestionAggregate;

public class Question : AuditableAggregateRoot
{
    public required string UserId { get; set; }
    public QuestionAnswer? Answer { get; set; }
    private List<TestQuestion> _testQuestions = new();
    public IReadOnlyCollection<TestQuestion> TestQuestions => _testQuestions.AsReadOnly();
    public required string Description { get; set; }
    public required string Title { get; set; }
    public required QuestionType QuestionType { get; set; }
    /// <summary>What takers see: the content with every answer removed (jsonb).</summary>
    public required string SerializedUnAnsweredContent { get; set; }

    public QuestionBase UnansweredContent => QuestionContent.Parse(QuestionType, SerializedUnAnsweredContent).Value;

    public const int MaxTags = 20;
    public const int MaxTagLength = 50;

    /// <summary>Lower-case labels for organising the question bank.</summary>
    public List<string> Tags { get; set; } = [];

    /// <summary>Set when the author deletes the question; it leaves the bank but past attempts still show it.</summary>
    public DateTime? ArchivedAt { get; set; }

    private readonly List<QuestionVersion> _versions = [];
    public IReadOnlyCollection<QuestionVersion> Versions => _versions.AsReadOnly();

    /// <summary>The latest version's number; versions are only ever added, so the latest is current.</summary>
    public int CurrentVersionNumber { get; set; }

    /// <summary>Needs the latest version loaded (see the loaders' Include of Versions).</summary>
    public QuestionVersion? CurrentVersion => _versions.FirstOrDefault(v => v.Number == CurrentVersionNumber);

    /// <summary>Records the current state as a new version if it differs from the latest one.</summary>
    public QuestionVersion Snapshot()
    {
        if (CurrentVersionNumber > 0 && CurrentVersion is null)
            throw new InvalidOperationException($"Load question {Id}'s current version before changing it.");

        var answerKey = Answer?.SerializedAnsweredContent ?? SerializedUnAnsweredContent;
        var latest = CurrentVersion;
        if (latest is not null && latest.Title == Title && latest.Description == Description &&
            latest.QuestionType == QuestionType && QuestionContent.SameJson(latest.SerializedAnsweredContent, answerKey))
            return latest;

        var version = new QuestionVersion
        {
            QuestionId = Id,
            Number = CurrentVersionNumber + 1,
            Title = Title,
            Description = Description,
            QuestionType = QuestionType,
            SerializedUnAnsweredContent = SerializedUnAnsweredContent,
            SerializedAnsweredContent = answerKey
        };
        _versions.Add(version);
        CurrentVersionNumber = version.Number;
        return version;
    }

    public void SetTags(IEnumerable<string> tags) => Tags = NormalizeTags(tags);

    public static List<string> NormalizeTags(IEnumerable<string> tags) => tags
        .Select(t => t.Trim().ToLowerInvariant())
        .Where(t => t.Length > 0)
        .Select(t => t.Length > MaxTagLength ? t[..MaxTagLength] : t)
        .Distinct()
        .Take(MaxTags)
        .ToList();

    public void Archive(DateTime nowUtc) => ArchivedAt ??= nowUtc;

    public static Question Create(string description,
        string title,
        string userId,
        QuestionType questionType,
        string serializedQuestionContent,
        string? testId = null
        )
    {
        var question = new Question
        {
            Description = description,
            Title = title,
            UserId = userId,
            QuestionType = questionType,
            SerializedUnAnsweredContent = QuestionHelper.SetUnAnsweredContent(questionType, serializedQuestionContent),
        };
        question.Answer = new QuestionAnswer()
        {
            QuestionId = question.Id,
            Question = question,
            SerializedAnsweredContent = serializedQuestionContent
        };
        question.Snapshot();
        if (testId != null)
        {
            question._testQuestions.Add(new TestQuestion()
            {
                TestId = testId,
                QuestionId = question.Id
            });
        }
        return question;
    }

    public Question Update(
        string description,
        string title,
        string serializedAnsweredContent)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Description cannot be empty", nameof(description));

        if (string.IsNullOrWhiteSpace(serializedAnsweredContent))
            throw new ArgumentException("Question content cannot be empty", nameof(serializedAnsweredContent));

        Description = description;
        Title = title;
        if (!QuestionContent.SameJson(Answer?.SerializedAnsweredContent, serializedAnsweredContent))
        {
            SerializedUnAnsweredContent = QuestionHelper.SetUnAnsweredContent(QuestionType, serializedAnsweredContent);
            if (Answer != null)
            {
                Answer.SerializedAnsweredContent = serializedAnsweredContent;
            }
        }
        Snapshot();
        return this;
    }
}