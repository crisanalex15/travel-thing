using Itinerar.Domain.Sessions;
using Itinerar.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Itinerar.Infrastructure.Persistence.Configurations;

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();

        // SHA-256 în Base64Url: 43 de caractere.
        builder.Property(t => t.TokenHash).HasMaxLength(64).IsRequired();
        builder.HasIndex(t => t.TokenHash).IsUnique();

        builder.Property(t => t.ClientType).HasConversion<string>().HasMaxLength(16);
        builder.Property(t => t.RevokedReason).HasConversion<string>().HasMaxLength(32);

        // Control de concurență pe coloana de sistem xmin din PostgreSQL: dacă două cereri rotesc
        // același token simultan, a doua primește conflict în loc să creeze încă un token valid.
        builder.Property<uint>("Version").IsRowVersion();

        builder.HasIndex(t => t.SessionId);
        builder.HasIndex(t => t.UserId);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
