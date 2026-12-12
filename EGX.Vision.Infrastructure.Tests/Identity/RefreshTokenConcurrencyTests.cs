using EGX.Vision.Persistence;
using EGX.Vision.Persistence.Identity;
using Microsoft.EntityFrameworkCore;

namespace EGX.Vision.Infrastructure.Tests.Identity;

public sealed class RefreshTokenConcurrencyTests
{
    [Fact]
    public async Task ConcurrentRotationOfOneToken_OnlyOneWins_AndReuseRevokesFamily()
    {
        var connection = Environment.GetEnvironmentVariable("EGX_TEST_POSTGRES_CONNECTION");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("EGX_TEST_POSTGRES_CONNECTION must point to the disposable PostgreSQL test database.");

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .UseSnakeCaseNamingConvention()
            .Options;
        await using (var setup = new AppDbContext(options))
        {
            await setup.Database.MigrateAsync();
            await setup.RefreshTokens.ExecuteDeleteAsync();
            await setup.Users.ExecuteDeleteAsync();
            await setup.Roles.ExecuteDeleteAsync();
        }

        var userId = Guid.NewGuid();
        var familyId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        await using (var seed = new AppDbContext(options))
        {
            seed.Users.Add(new ApplicationUser
            {
                Id = userId,
                UserName = "refresh-test@example.invalid",
                NormalizedUserName = "REFRESH-TEST@EXAMPLE.INVALID",
                Email = "refresh-test@example.invalid",
                NormalizedEmail = "REFRESH-TEST@EXAMPLE.INVALID",
                EmailConfirmed = true,
                SecurityStamp = Guid.NewGuid().ToString()
            });
            await seed.SaveChangesAsync();
            await new EfRefreshTokenStore(seed).SaveAsync(userId, familyId, "initial-token", now.AddDays(1), now.AddDays(30), CancellationToken.None);
        }

        async Task<bool> Rotate(string replacement)
        {
            await using var context = new AppDbContext(options);
            return await new EfRefreshTokenStore(context).RotateAsync("initial-token", replacement, now.AddDays(1), now, CancellationToken.None);
        }

        var outcomes = await Task.WhenAll(Rotate("replacement-a"), Rotate("replacement-b"));
        Assert.Single(outcomes, outcome => outcome);

        await using (var context = new AppDbContext(options))
        {
            var activeBeforeReuse = await context.RefreshTokens.CountAsync(token => token.FamilyId == familyId && token.RevokedAt == null);
            Assert.Equal(1, activeBeforeReuse);
            var store = new EfRefreshTokenStore(context);
            Assert.Null(await store.FindAsync("initial-token", now.AddMinutes(1), CancellationToken.None));
            Assert.False(await store.IsSessionActiveAsync(userId, familyId, now.AddMinutes(1), CancellationToken.None));
        }
    }

    [Fact]
    public async Task ConcurrentRotationAndLogout_LogoutLeavesNoActiveSessionToken()
    {
        var connection = Environment.GetEnvironmentVariable("EGX_TEST_POSTGRES_CONNECTION");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("EGX_TEST_POSTGRES_CONNECTION must point to the disposable PostgreSQL test database.");
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection).UseSnakeCaseNamingConvention().Options;
        await using (var setup = new AppDbContext(options))
        {
            await setup.Database.MigrateAsync();
            await setup.RefreshTokens.ExecuteDeleteAsync();
            await setup.Users.ExecuteDeleteAsync();
            await setup.Roles.ExecuteDeleteAsync();
        }
        var userId = Guid.NewGuid();
        var familyId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        await using (var seed = new AppDbContext(options))
        {
            seed.Users.Add(new ApplicationUser { Id = userId, UserName = "race@example.invalid", NormalizedUserName = "RACE@EXAMPLE.INVALID", Email = "race@example.invalid", NormalizedEmail = "RACE@EXAMPLE.INVALID", EmailConfirmed = true, SecurityStamp = Guid.NewGuid().ToString() });
            await seed.SaveChangesAsync();
            await new EfRefreshTokenStore(seed).SaveAsync(userId, familyId, "race-token", now.AddDays(1), now.AddDays(30), CancellationToken.None);
        }
        async Task<bool> Rotate()
        {
            await using var context = new AppDbContext(options);
            return await new EfRefreshTokenStore(context).RotateAsync("race-token", "race-replacement", now.AddDays(1), now, CancellationToken.None);
        }
        async Task Logout()
        {
            await using var context = new AppDbContext(options);
            await new EfRefreshTokenStore(context).RevokeFamilyAsync("race-token", now, CancellationToken.None);
        }
        await Task.WhenAll(Rotate(), Logout());
        await using var verify = new AppDbContext(options);
        Assert.False(await new EfRefreshTokenStore(verify).IsSessionActiveAsync(userId, familyId, now, CancellationToken.None));
    }
}
