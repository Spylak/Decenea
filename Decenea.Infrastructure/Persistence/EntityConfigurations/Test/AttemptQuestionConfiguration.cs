using Decenea.Domain.Aggregates.TestAggregate;
using Decenea.Infrastructure.Persistence.EntityConfigurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Decenea.Infrastructure.Persistence.EntityConfigurations.Test;

public class AttemptQuestionConfiguration : BaseEntityConfiguration<AttemptQuestion>
{
    public override void Configure(EntityTypeBuilder<AttemptQuestion> builder)
    {
        base.Configure(builder);
        builder.ToTable(name: "AttemptQuestions");

        builder.Property(q => q.TestUserId).HasMaxLength(26).IsRequired();
        builder.Property(q => q.QuestionId).HasMaxLength(26).IsRequired();
        builder.Property(q => q.QuestionVersionId).HasMaxLength(26).IsRequired();
        builder.Property(q => q.SerializedContent).HasColumnType("jsonb");
        builder.HasIndex(q => new { q.TestUserId, q.QuestionId }).IsUnique();

        builder.HasOne(q => q.TestUser)
            .WithMany(u => u.Paper)
            .HasForeignKey(q => q.TestUserId)
            .OnDelete(DeleteBehavior.Cascade);

        // A version stays as long as any attempt was given it.
        builder.HasOne(q => q.QuestionVersion)
            .WithMany()
            .HasForeignKey(q => q.QuestionVersionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
