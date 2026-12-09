using Decenea.Common.Enums;
using Decenea.Common.DataTransferObjects.Group;
using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.DataTransferObjects.User;

namespace Decenea.WebApp.Models;

public class TestModel
{
    public string Id { get; set; } = Ulid.NewUlid().ToString();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public int MinutesToComplete { get; set; }
    public ResultsVisibility ResultsVisibility { get; set; }
    /// <summary>UTC; null releases results as soon as an attempt is graded.</summary>
    public DateTime? ResultsReleaseAt { get; set; }
    public bool ShuffleQuestions { get; set; }
    public bool ShuffleOptions { get; set; }
    public List<QuestionPoolDto> Pools { get; set; } = [];
    public DateTime? StartingTime { get; set; }
    /// <summary>Server deadline (UTC) for the current user's attempt.</summary>
    public DateTime? EndTime { get; set; }
    /// <summary>Seconds left when the test was loaded, as computed by the server.</summary>
    public int? SecondsRemaining { get; set; }
    /// <summary>The current user's attempt; Submitted or Expired means the answers are locked.</summary>
    public AttemptStatus AttemptStatus { get; set; }
    public int AttemptNumber { get; set; }
    public int? MaxAttempts { get; set; }
    public bool CanStartNewAttempt { get; set; }
    public DateTime? FinishTime => EndTime ?? StartingTime?.AddMinutes(MinutesToComplete);
    public bool IsActive { get; set; }
    public bool IsDraft { get; set; }
    public List<GenericQuestionModel> GenericQuestionModels { get; set; } = [];
    public List<GroupDto> Groups { get; set; } = [];
    public List<TestUserDto> Users { get; set; } = [];
}