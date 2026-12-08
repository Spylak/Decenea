using Decenea.Application.Abstractions.Persistance;
using Decenea.Application.Features.Test.Grading;
using Decenea.Application.Mappers;
using Decenea.Common.DataTransferObjects.Test;
using Decenea.Domain.Aggregates.TestAggregate;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Commands.SubmitTest;

/// <summary>Finishes the user's attempt and locks its answers.</summary>
public class SubmitTestCommandHandler(IDeceneaDbContext dbContext) : ICommandHandler<SubmitTestCommand, ErrorOr<TestAttemptDto>>
{
    public async Task<ErrorOr<TestAttemptDto>> ExecuteAsync(SubmitTestCommand command, CancellationToken ct)
    {
        var attempt = await dbContext.Set<TestUser>()
            .WithGradingData()
            .Where(u => u.TestId == command.TestId && u.UserId == command.UserId)
            .OrderByDescending(u => u.AttemptNumber)
            .FirstOrDefaultAsync(ct);

        if (attempt is null)
            return Error.NotFound("Test.AttemptNotFound", "You have not started this test.");

        dbContext.ModifiedBy = command.UserId;
        var now = DateTime.UtcNow;
        var submitted = attempt.Submit(now);
        attempt.GradeIfFinished(now);

        // Saved even on failure: submitting late still records the expiry.
        var saved = await dbContext.SaveChangesAsync(ct);
        if (submitted.IsError)
            return submitted.Errors;
        if (saved.IsError)
            return saved.Errors;

        return attempt.ToAttemptDto();
    }
}
