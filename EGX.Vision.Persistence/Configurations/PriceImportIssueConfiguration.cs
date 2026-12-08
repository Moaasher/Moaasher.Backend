using EGX.Vision.Domain.Market;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EGX.Vision.Persistence.Configurations;

internal sealed class PriceImportIssueConfiguration : IEntityTypeConfiguration<PriceImportIssue>
{
    public void Configure(EntityTypeBuilder<PriceImportIssue> b)
    {
        b.ToTable("price_import_issues");
        b.HasKey(x => x.Id);
        b.Property(x => x.RawData).IsRequired();
        b.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
        b.HasOne<PriceImportRun>().WithMany().HasForeignKey(x => x.ImportRunId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ImportRunId, x.RowNumber }).IsUnique();
    }
}
