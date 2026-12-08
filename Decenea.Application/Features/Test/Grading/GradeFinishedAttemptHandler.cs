using Decenea.Application.Abstractions.Messaging;
using Decenea.Application.Abstractions.Persistance;
using Decenea.Domain.Aggregates.TestAggregate;
using Microsoft.EntityFrameworkCore;

namespace Decenea.Application.Features.Test.Grading;

/// <summary>
/// Grades attempts that finished without a submit request (expired by the job or on the taker's return).
/// Submitted attempts are graded immediately and skipped here.
/// </summary>
public sealed class GradeFinishedAttemptHandler(IDeceneaDbContext dbContext) : IDomainEventHandler<TestAttemptFinished>
{
    public const string ModifiedBy = "grading";

    public async Task HandleAsync(TestAttemptFinished domainEvent, CancellationToken cancellationToken)
    {
        var attempt = await dbContext.Set<TestUser>()
            .WithGradingData()
            .FirstOrDefaultAsync(u => u.Id == domainEvent.AttemptId, cancellationToken);

        if (attempt is null || !attempt.GradeIfFinished(DateTime.UtcNow))
            return;

        dbContext.ModifiedBy = ModifiedBy;
        var saved = await dbContext.SaveChangesAsync(cancellationToken);
        if (saved.IsError)
            throw new InvalidOperationException($"Saving the grade for attempt {attempt.Id} failed: {saved.FirstError.Description}");
    }
}
