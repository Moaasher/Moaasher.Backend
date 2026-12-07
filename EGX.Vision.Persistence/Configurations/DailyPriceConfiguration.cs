using EGX.Vision.Domain.Companies;
using EGX.Vision.Domain.Market;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text; 
namespace EGX.Vision.Persistence.Configurations
{
    internal sealed class DailyPriceConfiguration : IEntityTypeConfiguration<DailyPrice>
    {
        public void Configure(EntityTypeBuilder<DailyPrice> b)
        {
            b.ToTable("daily_prices");
            b.HasKey(x => x.Id);

            b.Property(x => x.Open).HasPrecision(18, 4);
            b.Property(x => x.High).HasPrecision(18, 4);
            b.Property(x => x.Low).HasPrecision(18, 4);
            b.Property(x => x.Close).HasPrecision(18, 4);
            b.HasOne(x => x.Company)
             .WithMany()
             .HasForeignKey(x => x.CompanyId)
             .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.CompanyId, x.Date }).IsUnique();

           
        }
    }
}
