using System.Text.Json;
using System.Text.Json.Serialization;
using Decenea.Application.Abstractions.Persistance;
using ErrorOr;
using Decenea.Domain.Common;
using Decenea.Domain.Common.Enums;
using Decenea.Domain.Helpers;
using Decenea.Infrastructure.Outbox;
using Decenea.Infrastructure.Persistence.Converters;
using Decenea.Infrastructure.Persistence.DataSeed;
using Decenea.Infrastructure.Persistence.EntityConfigurations;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Update;
using Serilog;


namespace Decenea.Infrastructure.Persistence;

file static class AuditLogJsonSerializerOptions
{
    public static JsonSerializerOptions JsonSerializerOptions = new JsonSerializerOptions
    {
        ReferenceHandler = ReferenceHandler.Preserve,
        MaxDepth = 64
    };
}

internal class DeceneaDbContext : DbContext, IDeceneaDbContext
{
    public string? ModifiedBy { get; set; }

    public DeceneaDbContext(DbContextOptions<DeceneaDbContext> options) : base(options)
    {
    }

    protected sealed override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<DateTime>()
            .HaveConversion(typeof(DateTimeToDateTimeUtc));
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        ApplicationUserSeed.Seed(builder);
        builder.ApplyConfigurations();
    }

    public new DbSet<T> Set<T>() where T : Versioned
    {
        return base.Set<T>();
    }

    public new async Task<ErrorOr<object>> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await SaveChangesAsync(null, cancellationToken);
    }

    public async Task<ErrorOr<object>> SaveChangesAsync(string? modifiedBy = null,
        CancellationToken cancellationToken = default)
    {
        modifiedBy ??= ModifiedBy;
        if (modifiedBy is null)
            return Error.Failure(description: "Unable to save changes.");

        await ProcessAuditableEntities(modifiedBy);
        AddDomainEventsToOutbox(modifiedBy);

        try
        {
            // One transaction: the data changes and the events that describe them commit together.
            await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Error.Conflict(description: "Unable to save changes due to invalid data.");
        }

        return "Successful process.";
    }

    private void AddDomainEventsToOutbox(string createdBy)
    {
        var sources = ChangeTracker.Entries<IHasDomainEvents>()
            .Select(entry => entry.Entity)
            .Where(entity => entity.DomainEvents.Count > 0)
            .ToList();

        foreach (var source in sources)
        {
            foreach (var domainEvent in source.DomainEvents)
                Set<OutboxMessage>().Add(OutboxMessage.From(domainEvent, createdBy));

            source.ClearDomainEvents();
        }
    }

    private async Task ProcessAuditableEntities(string createdBy)
    {
        try
        {
            var entityEntryList = ChangeTracker.Entries()
                .Where(x => x.State is EntityState.Modified or EntityState.Added or EntityState.Deleted)
                .ToList();

            var dateTimeUtcNow = DateTime.UtcNow;

            foreach (var entityEntry in entityEntryList)
            {
                // Outbox bookkeeping is not domain data.
                if (entityEntry.Entity is OutboxMessage)
                    continue;

                if (entityEntry.Entity is IAuditableEntity auditable)
                {
                    if (entityEntry.State == EntityState.Added)
                    {
                        auditable.CreatedBy = createdBy;
                        auditable.CreatedByTimestampUtc = dateTimeUtcNow;
                    }
                    else if (entityEntry.State == EntityState.Modified)
                    {
                        auditable.Version = RandomStringGenerator.RandomString(8);
                    }

                    auditable.LastModifiedBy = createdBy;
                    auditable.LastModifiedByTimestampUtc = dateTimeUtcNow;
                }

                var entityId = GetEntityKeyString(entityEntry);
                if (!string.IsNullOrWhiteSpace(entityId))
                {
                    var auditLog = new AuditLog()
                    {
                        EntityId = entityId,
                        EntityType = entityEntry.Entity.GetType().ToString(),
                        ExecutedOperation = (ExecutedOperation)entityEntry.State,
                        OperationExecutedAt = dateTimeUtcNow,
                        DataAfterExecutedOperation = JsonSerializer.Serialize(entityEntry.Entity, AuditLogJsonSerializerOptions.JsonSerializerOptions)
                    };

                    await AddAsync(auditLog);
                }
                else
                {
                    Log.Error("The entityId for: {entityEntry} was not found", entityEntry);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("There was something wrong while ProcessAuditableEntities : {ex}", ex);
        }
    }

    private string GetEntityKeyString(EntityEntry entityEntry)
    {
        var keyProperties = entityEntry
            .Metadata
            .FindPrimaryKey()?
            .Properties;

        if (keyProperties == null || !keyProperties.Any())
            return string.Empty;

        var keyValues = new List<object>();
        foreach (var property in keyProperties)
        {
            var value = entityEntry.Property(property.Name).CurrentValue
                        ?? entityEntry.Property(property.Name).OriginalValue;

            // For new entities, use the local value if available
            if (entityEntry.State == EntityState.Added)
            {
                value = entityEntry.Property(property.Name).CurrentValue;
            }

            keyValues.Add(value ?? "");
        }

        if (keyValues.Count == 1)
            return keyValues[0].ToString() ?? string.Empty;

        return JsonSerializer.Serialize(keyValues);
    }
}