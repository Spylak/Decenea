using Decenea.Application.Helpers;
using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Common.Extensions;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Commands.UpdateTest;

public class UpdateTestCommandHandler : ICommandHandler<UpdateTestCommand, ErrorOr<TestDto>>
{
    private readonly IDeceneaDbContext _dbContext;

    public UpdateTestCommandHandler(IDeceneaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ErrorOr<TestDto>> ExecuteAsync(UpdateTestCommand command,
        CancellationToken cancellationToken)
    {
        var contentErrors = ContentValidation.Validate(command.Questions);
        if (contentErrors.Count > 0)
            return contentErrors;

        var existingTest = await _dbContext
            .Set<Domain.Aggregates.TestAggregate.Test>()
            .Include(i => i.Pools)
            .Include(i => i.TestQuestions)
            .ThenInclude(i => i.Question)
            .ThenInclude(q => q!.Answer)
            .Include(i => i.TestQuestions)
            .ThenInclude(i => i.Question)
            .ThenInclude(q => q!.Versions.OrderByDescending(v => v.Number).Take(1))
            .AsSplitQuery()
            .FirstOrDefaultAsync(i => i.Id == command.Id &&
                                      i.UserId == command.UserId, cancellationToken);

        if (existingTest is null)
            return Error.NotFound(description: "Test not found.");

        if (existingTest.Version != command.Version)
        {
            return ErrorOrExt.ConcurrencyError(existingTest.TestToTestDto());
        }

        Domain.Aggregates.TestAggregate.Test.Update(existingTest, command.Title,
            command.Description, command.Questions?
                .Select(q => q.QuestionDtoToQuestion())
                .ToList(), command.MinutesToComplete);
        existingTest.ShuffleQuestions = command.ShuffleQuestions;
        existingTest.ShuffleOptions = command.ShuffleOptions;
        var pools = existingTest.SetPools(command.Pools.Select(p => (p.Tag, p.DrawCount, p.Weight)));
        if (pools.IsError)
            return pools.Errors;

        existingTest.ResultsVisibility = command.ResultsVisibility;
        existingTest.ResultsReleaseAt = command.ResultsReleaseAt?.ToUniversalTime();

        foreach (var dto in command.Questions ?? [])
        {
            if (dto.Id is not null)
                existingTest.SetQuestionPlacement(dto.Id, dto.Weight, dto.Order);
        }

        _dbContext.Set<Domain.Aggregates.TestAggregate.Test>().Update(existingTest);
        var result = await _dbContext.SaveChangesAsync(cancellationToken);
        if (result.IsError)
            return result.Errors;

        return existingTest.TestToTestDto();
    }
}