using Decenea.Domain.Aggregates.TestAggregate;
using Decenea.Infrastructure.Persistence.EntityConfigurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Decenea.Infrastructure.Persistence.EntityConfigurations.Test;

public class TestPoolConfiguration : BaseEntityConfiguration<TestPool>
{
    public override void Configure(EntityTypeBuilder<TestPool> builder)
    {
        base.Configure(builder);
        builder.ToTable(name: "TestPools");

        builder.Property(p => p.TestId).HasMaxLength(26).IsRequired();
        builder.Property(p => p.Tag).HasMaxLength(Domain.Aggregates.QuestionAggregate.Question.MaxTagLength).IsRequired();
        builder.HasIndex(p => new { p.TestId, p.Tag }).IsUnique();

        builder.HasOne<Domain.Aggregates.TestAggregate.Test>()
            .WithMany(t => t.Pools)
            .HasForeignKey(p => p.TestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
