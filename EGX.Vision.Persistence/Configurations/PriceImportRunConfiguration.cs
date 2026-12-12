using EGX.Vision.Domain.Market;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EGX.Vision.Persistence.Configurations;

internal sealed class PriceImportRunConfiguration : IEntityTypeConfiguration<PriceImportRun>
{
    public void Configure(EntityTypeBuilder<PriceImportRun> b)
    {
        b.ToTable("price_import_runs");
        b.HasKey(x => x.Id);
        b.Property(x => x.SourceFileName).HasMaxLength(255).IsRequired();
        b.Property(x => x.StartedByUserId).IsRequired(false);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        b.HasOne<EGX.Vision.Domain.Companies.Company>()
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.CompanyId, x.StartedAt });
    }
}
