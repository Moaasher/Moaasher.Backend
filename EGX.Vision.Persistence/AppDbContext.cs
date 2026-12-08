using EGX.Vision.Domain.Companies;
using EGX.Vision.Domain.Market;
using Microsoft.EntityFrameworkCore;

namespace EGX.Vision.Persistence
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Company> Companies => Set<Company>();
        public DbSet<DailyPrice> DailyPrices => Set<DailyPrice>();
        public DbSet<PriceImportRun> PriceImportRuns => Set<PriceImportRun>();
        public DbSet<PriceImportIssue> PriceImportIssues => Set<PriceImportIssue>();

        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);
            mb.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }
    }
}
