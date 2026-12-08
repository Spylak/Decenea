using Decenea.Application.Abstractions.Persistance;
using Decenea.Domain.Common;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Quartz;
using Serilog;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace Decenea.Infrastructure.Outbox;

[DisallowConcurrentExecution]
internal sealed class ProcessOutboxMessagesJob : IJob
{
    private readonly IDeceneaDbContext _dbContext;

    public ProcessOutboxMessagesJob(IDeceneaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async ValueTask Execute(IJobExecutionContext context, CancellationToken cancellationToken = default)
    {
        Log.Information("Beginning to process outbox messages");
        
        var outboxMessages = await _dbContext
            .Set<OutboxMessage>()
            .Where(i => i.ProcessedOnUtc == null)
            .ToListAsync(cancellationToken);
        
        await using var transaction = await _dbContext
            .Database
            .BeginTransactionAsync(cancellationToken);

        foreach (var outboxMessageGroup in outboxMessages.GroupBy(i => i.CreatedBy))
        {
            var error = string.Empty;
            await transaction.CreateSavepointAsync("OuterLoop", cancellationToken);
            try
            {
                foreach (var outboxMessage in outboxMessageGroup)
                {
                    var domainEvent = JsonSerializer.Deserialize<IDomainEvent>(outboxMessage.DomainEvent)!;
                    await domainEvent.PublishAsync(Mode.WaitForAll, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                await transaction.RollbackToSavepointAsync("OuterLoop", cancellationToken);
                Log.Error(
                    ex,
                    "Exception while batch processing outbox messages with trace Id {traceId}",
                    outboxMessageGroup.Key);
                error = ex.Message;
            }

            foreach (var outboxMessage in outboxMessageGroup)
            {
                outboxMessage.ProcessedOnUtc = DateTime.UtcNow;
                outboxMessage.Error = error;
            }
        }

        _dbContext.Set<OutboxMessage>().UpdateRange(outboxMessages);
        await transaction.CommitAsync(cancellationToken);
        Log.Information("Completed processing outbox messages");
    }
}