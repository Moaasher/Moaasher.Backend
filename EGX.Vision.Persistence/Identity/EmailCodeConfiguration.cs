using EGX.Vision.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EGX.Vision.Persistence.Identity;

public sealed class EmailCodeConfiguration : IEntityTypeConfiguration<EmailCode>
{
    public void Configure(EntityTypeBuilder<EmailCode> builder)
    {
        builder.ToTable("email_codes");
        builder.HasKey(code => new { code.UserId, code.Purpose });
        builder.Property(code => code.Purpose)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();
        builder.Property(code => code.CodeHash)
            .HasMaxLength(512)
            .IsRequired();
        builder.Property(code => code.ExpiresAt).IsRequired();
        builder.Property(code => code.Attempts).IsRequired();
        builder.Property(code => code.RecentSendTimes)
            .HasColumnType("timestamp with time zone[]")
            .IsRequired();
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(code => code.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
