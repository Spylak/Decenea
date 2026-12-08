using Decenea.Application.Abstractions.Persistance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Quartz;
using Serilog;

namespace Decenea.Infrastructure.Outbox;

/// <summary>
/// Publishes outbox messages to their domain event handlers, oldest first. Each message is saved
/// on its own, so one failing handler does not hold back the rest; failures are retried on later runs.
/// </summary>
[DisallowConcurrentExecution]
internal sealed class ProcessOutboxMessagesJob(
    IDeceneaDbContext dbContext,
    IServiceProvider services,
    IOptions<OutboxOptions> options) : IJob
{
    public const string ModifiedBy = "outbox";

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        var messages = await dbContext.Set<OutboxMessage>()
            .Where(m => m.ProcessedOnUtc == null)
            .OrderBy(m => m.OccurredOnUtc)
            .Take(options.Value.BatchSize)
            .ToListAsync(cancellationToken);

        if (messages.Count == 0)
            return;

        dbContext.ModifiedBy = ModifiedBy;
        foreach (var message in messages)
        {
            try
            {
                var domainEvent = message.ToDomainEvent();
                await DomainEventDispatcher.DispatchAsync(services, domainEvent, cancellationToken);
                message.MarkPublished(DateTime.UtcNow);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                Log.Error(ex, "Publishing outbox message {MessageId} ({Type}) failed, attempt {Attempt}",
                    message.Id, message.Type, message.Attempts + 1);
                message.MarkFailed(DateTime.UtcNow, ex.Message);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }

        Log.Debug("Processed {Count} outbox messages", messages.Count);
    }
}
