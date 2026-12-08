using Decenea.Application.Abstractions.Persistance;
using Decenea.Common.Enums;
using Decenea.Domain.Aggregates.TestAggregate;
using Microsoft.EntityFrameworkCore;
using Quartz;
using Serilog;

namespace Decenea.Infrastructure.Attempts;

public sealed class AttemptExpiryOptions
{
    public const string SectionName = "Attempts";
    public int ExpiryIntervalSeconds { get; init; } = 60;
    public int BatchSize { get; init; } = 200;
}

/// <summary>Closes open attempts whose deadline has passed, so they finish even if the taker never comes back.</summary>
[DisallowConcurrentExecution]
internal sealed class ExpireAttemptsJob(IDeceneaDbContext dbContext, Microsoft.Extensions.Options.IOptions<AttemptExpiryOptions> options) : IJob
{
    public const string ModifiedBy = "attempt-expiry";

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow - TestUser.SubmissionGracePeriod;
        var overdue = await dbContext.Set<TestUser>()
            .Where(u => u.Status == AttemptStatus.InProgress && u.EndTime != DateTime.MaxValue && u.EndTime < cutoff)
            .OrderBy(u => u.EndTime)
            .Take(options.Value.BatchSize)
            .ToListAsync(cancellationToken);

        if (overdue.Count == 0)
            return;

        var now = DateTime.UtcNow;
        foreach (var attempt in overdue)
            attempt.ExpireIfOverdue(now);

        dbContext.ModifiedBy = ModifiedBy;
        var saved = await dbContext.SaveChangesAsync(cancellationToken);
        if (saved.IsError)
            Log.Warning("Expiring {Count} attempts conflicted; they are retried on the next run", overdue.Count);
        else
            Log.Information("Expired {Count} overdue attempts", overdue.Count);
    }
}
