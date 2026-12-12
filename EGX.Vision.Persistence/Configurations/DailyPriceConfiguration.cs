using EGX.Vision.Domain.Market;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EGX.Vision.Persistence.Configurations;

internal sealed class DailyPriceConfiguration : IEntityTypeConfiguration<DailyPrice>
{
    public void Configure(EntityTypeBuilder<DailyPrice> builder)
    {
        builder.ToTable("daily_prices");
        builder.HasKey(price => price.Id);

        builder.Property(price => price.Open).HasPrecision(
            18,
            4);
        builder.Property(price => price.High).HasPrecision(
            18,
            4);
        builder.Property(price => price.Low).HasPrecision(
            18,
            4);
        builder.Property(price => price.Close).HasPrecision(
            18,
            4);
        builder.HasOne(price => price.Company)
            .WithMany()
            .HasForeignKey(price => price.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(price => new { price.CompanyId, price.Date }).IsUnique();
    }
}
