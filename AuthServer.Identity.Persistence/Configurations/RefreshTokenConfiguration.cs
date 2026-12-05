using AuthServer.Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AuthServer.Identity.Persistence.Configurations;

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RevokedDate).IsConcurrencyToken();
        builder.Property(x => x.Token).IsRequired().HasMaxLength(200);
        builder.Property(x => x.SecurityStamp).IsRequired().HasMaxLength(256);
        builder.Property(x => x.CreatedByIp).IsRequired().HasMaxLength(64);
        builder.Property(x => x.RevokedByIp).IsRequired(false).HasMaxLength(64);
        builder.Property(x => x.ReplacedByToken).IsRequired(false).HasMaxLength(200);
        builder.Property(x => x.ReasonRevoked).IsRequired(false).HasMaxLength(256);

        builder.HasIndex(x => x.Token).IsUnique();
        builder.HasIndex(x => x.FamilyId);
        builder.HasIndex(x => new { x.UserId, x.RevokedDate });
        builder.HasIndex(x => new { x.CreatedDate, x.Expires, x.AbsoluteExpiresAt })
            .HasDatabaseName("IX_RefreshTokens_Active_CreatedDate")
            .HasFilter("\"RevokedDate\" IS NULL");

        builder.HasOne(x => x.User)
            .WithMany(x => x.RefreshTokens)
            .HasForeignKey(x => x.UserId);
    }
}
