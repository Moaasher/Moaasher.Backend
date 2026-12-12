using EGX.Vision.Domain.Companies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EGX.Vision.Persistence.Configurations;

internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("companies");
        builder.HasKey(company => company.Id);
        builder.Property(company => company.Symbol).HasMaxLength(20).IsRequired();
        builder.HasIndex(company => company.Symbol).IsUnique();
        builder.Property(company => company.NameEn).HasMaxLength(200).IsRequired();
        builder.Property(company => company.NameAr).HasMaxLength(200).IsRequired();
    }
}
