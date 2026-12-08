using Decenea.Domain.Aggregates.UserAggregate;
using Decenea.Infrastructure.Persistence.EntityConfigurations.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Decenea.Infrastructure.Persistence.EntityConfigurations.User;

public class RefreshTokenConfiguration : AuditableEntityConfiguration<RefreshToken>
{
    public override void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        base.Configure(builder);
        builder.ToTable(name: "RefreshTokens");

        builder.Property(t => t.UserId).HasMaxLength(26).IsRequired();
        builder.Property(t => t.TokenHash).HasMaxLength(64).IsRequired();
        builder.Property(t => t.FamilyId).HasMaxLength(26).IsRequired();
        builder.Property(t => t.Device).HasMaxLength(RefreshToken.MaxDeviceLength);
        builder.Property(t => t.RevokedReason).HasMaxLength(50);
        builder.Property(t => t.ReplacedByTokenId).HasMaxLength(26);

        builder.HasIndex(t => t.TokenHash).IsUnique();
        builder.HasIndex(t => t.FamilyId);

        builder.HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
