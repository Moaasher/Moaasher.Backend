using EGX.Vision.Domain.Companies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace EGX.Vision.Persistence.Configurations
{
     internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
    {
        public void Configure(EntityTypeBuilder<Company> b)
        {
            b.ToTable("companies");
            b.HasKey(x => x.Id);
            b.Property(x => x.Symbol).HasMaxLength(20).IsRequired();
            b.HasIndex(x => x.Symbol).IsUnique();
            b.Property(x => x.NameEn).HasMaxLength(200).IsRequired();
            b.Property(x => x.NameAr).HasMaxLength(200).IsRequired();
        }
    }
}
