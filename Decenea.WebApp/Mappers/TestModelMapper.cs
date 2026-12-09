using Decenea.Common.DataTransferObjects.Test;
using Decenea.WebApp.Models;

namespace Decenea.WebApp.Mappers;

public static class TestModelMapper
{
    public static TestDto ToDto(this TestModel model, string userName, string userId)
    {
        return new TestDto
        {
            Id = model.Id,
            Title = model.Title,
            Description = model.Description,
            MinutesToComplete = model.MinutesToComplete,
            ResultsVisibility = model.ResultsVisibility,
            ResultsReleaseAt = model.ResultsReleaseAt,
            ShuffleQuestions = model.ShuffleQuestions,
            ShuffleOptions = model.ShuffleOptions,
            Pools = model.Pools,
            Version = model.Version,
            UserName = userName,
            StartingTime = model.StartingTime,
            UserId = userId,
            Questions = model.GenericQuestionModels.Select(q => q.ToDto()).ToList()
        };
    }

    public static TestModel ToTestModel(this TestDto dto)
    {
        return new TestModel
        {
            Id = dto.Id,
            Title = dto.Title,
            Description = dto.Description,
            MinutesToComplete = dto.MinutesToComplete,
            ResultsVisibility = dto.ResultsVisibility,
            ResultsReleaseAt = dto.ResultsReleaseAt,
            ShuffleQuestions = dto.ShuffleQuestions,
            ShuffleOptions = dto.ShuffleOptions,
            Pools = dto.Pools,
            Version = dto.Version,
            StartingTime = dto.StartingTime,
            GenericQuestionModels = dto
                .Questions
                .Select(q => q.ToGenericQuestionModel())
                .ToList(),
            Users = dto.TestUsers,
            Groups = dto.Groups
        };
    }

    public static TestModel ToTestModel(this ActiveTestDto dto)
    {
        var tesModel = new TestModel
        {
            Id = dto.Id,
            Title = dto.Title,
            Description = dto.Description,
            MinutesToComplete = dto.MinutesToComplete,
            Version = dto.Version,
            StartingTime = dto.StartingTime,
            EndTime = dto.EndTime,
            SecondsRemaining = dto.SecondsRemaining,
            AttemptStatus = dto.Status,
            AttemptNumber = dto.AttemptNumber,
            MaxAttempts = dto.MaxAttempts,
            CanStartNewAttempt = dto.CanStartNewAttempt,
            GenericQuestionModels = dto
                .Questions
                .Select(q => q.ToGenericQuestionModel())
                .ToList()
        };

        return tesModel;
    }
}