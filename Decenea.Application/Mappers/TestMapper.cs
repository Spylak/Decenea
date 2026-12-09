using Decenea.Common.DataTransferObjects.Question;
using Decenea.Common.DataTransferObjects.Answer;
using Decenea.Common.DataTransferObjects.Group;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Domain.Aggregates.TestAggregate;

namespace Decenea.Application.Mappers;

public static class TestMapper
{
    public static TestDto TestToTestDto(this Test test,
        TestDto? testDto = null,
        bool includeQuestions = false,
        bool includeTestUsers = false,
        bool includeTestGroups = false)
    {
        if (testDto != null)
        {
            testDto.Title = test.Title;
            testDto.Description = test.Description;
            testDto.MinutesToComplete = test.MinutesToComplete;
        }
        else
        {
            testDto = new TestDto
            {
                Version = test.Version,
                Title = test.Title,
                Description = test.Description,
                MinutesToComplete = test.MinutesToComplete
            };
        }
        testDto.Id = test.Id;
        testDto.ResultsVisibility = test.ResultsVisibility;
        testDto.ResultsReleaseAt = test.ResultsReleaseAt;
        testDto.ShuffleQuestions = test.ShuffleQuestions;
        testDto.ShuffleOptions = test.ShuffleOptions;
        testDto.Pools = test.Pools.Select(p => new QuestionPoolDto { Tag = p.Tag, DrawCount = p.DrawCount, Weight = p.Weight }).ToList();
        testDto.Questions = includeQuestions ? test.TestQuestions
            .Where(i => i.Question != null)
            .Select(i => i.Question!.QuestionToQuestionDto().WithPlacement(i))
            .ToList() : [];

        testDto.TestUsers = includeTestUsers
            ? test.TestUsers.Select(i => new TestUserDto
            {
                UserEmail = i.User?.Email ?? "Not Found",
                UserId = i.UserId,
            }).ToList()
            : [];

        testDto.Groups = includeTestGroups
            ? test.TestGroups
                .Select(i => new GroupDto
                {
                    Id = i.GroupId,
                    Name = i.Group?.Name ?? "Not Found",
                    Version = i.Group?.Version ?? "Not Found"
                }).ToList()
            : [];

        return testDto;
    }
    /// <summary>
    /// Maps a test for the user taking it. Only <paramref name="userId"/>'s own answers are included.
    /// </summary>
    public static ActiveTestDto TestToActiveTestDto(this Test test,
        string userId,
        DateTime nowUtc,
        ActiveTestDto? activeTestDto = null)
    {
        if (activeTestDto != null)
        {
            activeTestDto.Title = test.Title;
            activeTestDto.Description = test.Description;
            activeTestDto.MinutesToComplete = test.MinutesToComplete;
        }
        else
        {
            activeTestDto = new ActiveTestDto()
            {
                Version = test.Version,
                Title = test.Title,
                Description = test.Description,
                MinutesToComplete = test.MinutesToComplete
            };
        }
        activeTestDto.Id = test.Id;
        var attempt = test.TestUsers.Where(i => i.UserId == userId).MaxBy(i => i.AttemptNumber);

        // Takers see their attempt's paper: the versions they were given, in their order.
        activeTestDto.Questions = attempt is { Paper.Count: > 0 }
            ? attempt.Paper.OrderBy(p => p.Position).Select(p => p.ToQuestionDto()).ToList()
            : test.TestQuestions
                .Where(i => i.Question != null)
                .Select(i => i.Question!.QuestionToQuestionDto().WithPlacement(i))
                .ToList();
        activeTestDto.AttemptNumber = attempt?.AttemptNumber ?? 0;
        activeTestDto.AttemptsUsed = test.TestUsers.Count(i => i.UserId == userId);
        activeTestDto.StartingTime = attempt?.StartTime;
        activeTestDto.EndTime = attempt is { HasTimeLimit: true } ? attempt.EndTime : null;
        activeTestDto.SecondsRemaining = attempt is { IsOpen: true } ? attempt.SecondsRemainingAt(nowUtc) : attempt is null ? null : 0;
        activeTestDto.Status = attempt?.Status ?? Common.Enums.AttemptStatus.NotStarted;
        activeTestDto.FinishedAt = attempt?.FinishedAt;

        activeTestDto.TestAnswers = (attempt?.TestAnswers ?? [])
            .Select(i => new TestAnswerDto
            {
                QuestionId = i.QuestionId,
                Id = i.Id,
                SerializedQuestionContent = i.SerializedQuestionContent,
                Version = i.Version
            })
            .ToList();

        return activeTestDto;
    }

    public static QuestionDto ToQuestionDto(this AttemptQuestion paperQuestion) => new()
    {
        Id = paperQuestion.QuestionId,
        Title = paperQuestion.QuestionVersion?.Title ?? string.Empty,
        Description = paperQuestion.QuestionVersion?.Description ?? string.Empty,
        QuestionType = paperQuestion.QuestionVersion?.QuestionType ?? default,
        SerializedQuestionContent = paperQuestion.SerializedContent,
        Weight = paperQuestion.Weight,
        Order = paperQuestion.Position,
        VersionNumber = paperQuestion.QuestionVersion?.Number
    };

    public static QuestionDto WithPlacement(this QuestionDto dto, TestQuestion testQuestion)
    {
        dto.Weight = testQuestion.Weight;
        dto.Order = testQuestion.Order;
        return dto;
    }

    public static TestAttemptDto ToAttemptDto(this TestUser attempt) => new()
    {
        Id = attempt.Id,
        TestId = attempt.TestId,
        Status = attempt.Status,
        StartTime = attempt.StartTime,
        EndTime = attempt.HasTimeLimit ? attempt.EndTime : null,
        FinishedAt = attempt.FinishedAt
    };
}
