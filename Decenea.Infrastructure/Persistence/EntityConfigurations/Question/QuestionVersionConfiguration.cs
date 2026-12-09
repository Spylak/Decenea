using Decenea.Domain.Aggregates.QuestionAggregate;
using Decenea.Infrastructure.Persistence.EntityConfigurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Decenea.Infrastructure.Persistence.EntityConfigurations.Question;

public class QuestionVersionConfiguration : AuditableEntityConfiguration<QuestionVersion>
{
    public override void Configure(EntityTypeBuilder<QuestionVersion> builder)
    {
        base.Configure(builder);
        builder.ToTable(name: "QuestionVersions");

        builder.Property(v => v.QuestionId).HasMaxLength(26).IsRequired();
        builder.Property(v => v.Title).HasMaxLength(200).IsRequired();
        builder.Property(v => v.SerializedUnAnsweredContent).HasColumnType("jsonb");
        builder.Property(v => v.SerializedAnsweredContent).HasColumnType("jsonb");
        builder.HasIndex(v => new { v.QuestionId, v.Number }).IsUnique();

        builder.HasOne(v => v.Question)
            .WithMany(q => q.Versions)
            .HasForeignKey(v => v.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
