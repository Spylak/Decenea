using Decenea.Application.Helpers;
using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.Test;
using FastEndpoints;

namespace Decenea.Application.Features.Test.Commands.CreateTest;

public class CreateTestCommandHandler : ICommandHandler<CreateTestCommand, ErrorOr<TestDto>>
{
    private readonly IDeceneaDbContext _dbContext;

    public CreateTestCommandHandler(IDeceneaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ErrorOr<TestDto>> ExecuteAsync(CreateTestCommand command, CancellationToken cancellationToken)
    {
        var contentErrors = ContentValidation.Validate(command.Questions);
        if (contentErrors.Count > 0)
            return contentErrors;

        var questions = command.Questions?
            .Select(dto => (Dto: dto, Question: Domain.Aggregates.QuestionAggregate.Question.Create(
                dto.Description,
                dto.Title,
                command.UserId,
                dto.QuestionType,
                dto.SerializedQuestionContent)))
            .ToList();

        var createResult = Domain
            .Aggregates
            .TestAggregate
            .Test
            .Create(command.Title,
                command.Description,
                command.UserId,
                command.MinutesToComplete,
                questions?.Select(q => q.Question).ToList());

        createResult.ShuffleQuestions = command.ShuffleQuestions;
        createResult.ShuffleOptions = command.ShuffleOptions;
        var pools = createResult.SetPools(command.Pools.Select(p => (p.Tag, p.DrawCount, p.Weight)));
        if (pools.IsError)
            return pools.Errors;

        createResult.ResultsVisibility = command.ResultsVisibility;
        createResult.ResultsReleaseAt = command.ResultsReleaseAt?.ToUniversalTime();

        foreach (var (dto, question) in questions ?? [])
            createResult.SetQuestionPlacement(question.Id, dto.Weight, dto.Order);

        _dbContext.ModifiedBy = command.UserId;
        await _dbContext.Set<Domain.Aggregates.TestAggregate.Test>()
            .AddAsync(createResult, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return createResult.TestToTestDto();
    }
}