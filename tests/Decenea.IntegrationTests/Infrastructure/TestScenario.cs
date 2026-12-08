using System.Text.Json;
using Decenea.Common.DataTransferObjects.Group;
using Decenea.Common.DataTransferObjects.Question;
using Decenea.Common.DataTransferObjects.Question.QuestionTypes;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Enums;
using Decenea.Common.Requests.Group;
using Decenea.Common.Requests.Test;

namespace Decenea.IntegrationTests.Infrastructure;

/// <summary>
/// An author with a published test assigned to a group of takers.
/// </summary>
public sealed class TestScenario
{
    private TestScenario(ApiSession author, TestDto test, string groupId, IReadOnlyList<ApiSession> takers)
    {
        Author = author;
        Test = test;
        GroupId = groupId;
        Takers = takers;
    }

    public ApiSession Author { get; }
    public TestDto Test { get; }
    public string GroupId { get; }
    public IReadOnlyList<ApiSession> Takers { get; }
    public ApiSession Taker => Takers[0];

    public static async Task<TestScenario> CreateAsync(DeceneaApiFactory factory, int takers = 1, int minutesToComplete = 30,
        double? franceWeight = null, double? italyWeight = null,
        ResultsVisibility resultsVisibility = ResultsVisibility.ScoreOnly, DateTime? resultsReleaseAt = null)
    {
        var author = await ApiSession.CreateAsync(factory, UserRole.Member);
        var takerSessions = new List<ApiSession>();
        for (var i = 0; i < takers; i++)
            takerSessions.Add(await ApiSession.CreateAsync(factory));

        var created = await author.Tests.Create(new CreateTestRequest
        {
            Title = "Geography",
            Description = "Capitals",
            MinutesToComplete = minutesToComplete,
            ResultsVisibility = resultsVisibility,
            ResultsReleaseAt = resultsReleaseAt,
            Questions =
            [
                SingleChoiceQuestion("Capital of France", ["Paris", "Lyon"], "Paris", franceWeight),
                SingleChoiceQuestion("Capital of Italy", ["Rome", "Milan"], "Rome", italyWeight)
            ]
        });
        created.IsError.ShouldBeFalse(string.Join(", ", created.Messages.Values));

        var groups = await author.Groups.Create(new CreateGroupsRequest([new GroupDto { Name = "Class A" }]));
        groups.IsError.ShouldBeFalse(string.Join(", ", groups.Messages.Values));
        var groupId = groups.Data!.Single().Id;

        var members = await author.Groups.AddMembers(new AddGroupMembersRequest
        {
            GroupId = groupId,
            GroupMembers = takerSessions
                .Select(t => new AddGroupMemberDto { GroupUserEmail = t.Email, GroupRole = GroupRole.Member })
                .ToList()
        });
        members.IsError.ShouldBeFalse(string.Join(", ", members.Messages.Values));

        var synced = await author.Groups.SyncTests(new SyncTestsRequest { GroupId = groupId, TestIds = [created.Data!.Id] });
        synced.IsError.ShouldBeFalse(string.Join(", ", synced.Messages.Values));

        return new TestScenario(author, created.Data, groupId, takerSessions);
    }

    public static QuestionDto SingleChoiceQuestion(string text, List<string> choices, string picked, double? weight = null) => new()
    {
        Weight = weight,
        Title = text,
        Description = text,
        QuestionType = QuestionType.MultipleChoiceSingle,
        SerializedQuestionContent = Answer(text, choices, picked)
    };

    /// <summary>Serialized MultipleChoiceSingle content with <paramref name="picked"/> selected.</summary>
    public static string Answer(string text, List<string> choices, string picked) =>
        JsonSerializer.Serialize(new MultipleChoiceSingle
        {
            SubQuestions = [new MultipleChoiceSingle.SubQuestion { Text = text, Choices = choices, Picked = picked }]
        });

    public static string PickedChoice(string serializedContent) =>
        JsonSerializer.Deserialize<MultipleChoiceSingle>(serializedContent)!.SubQuestions.Single().Picked ?? string.Empty;
}
