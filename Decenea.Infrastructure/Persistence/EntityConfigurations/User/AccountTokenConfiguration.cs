using Decenea.Domain.Aggregates.UserAggregate;
using Decenea.Infrastructure.Persistence.EntityConfigurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Decenea.Infrastructure.Persistence.EntityConfigurations.User;

public class AccountTokenConfiguration : AuditableEntityConfiguration<AccountToken>
{
    public override void Configure(EntityTypeBuilder<AccountToken> builder)
    {
        base.Configure(builder);
        builder.ToTable(name: "AccountTokens");

        builder.Property(t => t.UserId).HasMaxLength(26).IsRequired();
        builder.Property(t => t.TokenHash).HasMaxLength(64).IsRequired();
        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasIndex(t => new { t.UserId, t.Purpose });

        builder.HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
