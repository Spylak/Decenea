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

        var createResult = Domain
            .Aggregates
            .TestAggregate
            .Test
            .Create(command.Title,
                command.Description,
                command.UserId,
                command.MinutesToComplete,
                command.Questions?.Select(i => Domain.Aggregates.QuestionAggregate.Question.Create(
                    i.Description,
                    i.Title,
                    command.UserId,
                    i.QuestionType,
                    i.SerializedQuestionContent
                )).ToList());

        _dbContext.ModifiedBy = command.UserId;
        await _dbContext.Set<Domain.Aggregates.TestAggregate.Test>()
            .AddAsync(createResult, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return createResult.TestToTestDto();
    }
}