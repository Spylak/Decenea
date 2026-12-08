using Decenea.Infrastructure.Outbox;
using Decenea.Infrastructure.Persistence.EntityConfigurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Decenea.Infrastructure.Persistence.EntityConfigurations;

public class OutboxMessageConfiguration : BaseEntityConfiguration<OutboxMessage>
{
    public override void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        base.Configure(builder);

        builder.Property(p => p.Type).HasMaxLength(300);
        builder.Property(p => p.DomainEvent).HasColumnType("jsonb");
        builder.Property(p => p.CreatedBy).HasMaxLength(50);

        // The job reads unprocessed messages in order.
        builder.HasIndex(p => new { p.ProcessedOnUtc, p.OccurredOnUtc });
    }
}
