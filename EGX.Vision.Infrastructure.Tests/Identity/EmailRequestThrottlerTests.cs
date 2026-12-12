using EGX.Vision.Infrastructure.Auth;
using Microsoft.Extensions.Logging.Abstractions;

namespace EGX.Vision.Infrastructure.Tests.Identity;

public sealed class EmailRequestThrottlerTests
{
    [Fact]
    public void TryAcquire_LimitsPerNormalizedEmailAndOperation_AndExpiresAfterWindow()
    {
        var clock = new ManualTimeProvider();
        var limiter = new EmailRequestThrottler(clock, NullLogger<EmailRequestThrottler>.Instance);

        Assert.True(limiter.TryAcquire("forgot-password", "Person@example.com"));
        Assert.True(limiter.TryAcquire("forgot-password", "person@example.com"));
        Assert.True(limiter.TryAcquire("forgot-password", "PERSON@example.com"));
        Assert.False(limiter.TryAcquire("forgot-password", "person@example.com"));
        Assert.True(limiter.TryAcquire("resend-confirmation", "person@example.com"));
        Assert.True(limiter.TryAcquire("forgot-password", "other@example.com"));

        clock.Advance(EmailRequestThrottler.Window + TimeSpan.FromSeconds(1));

        Assert.True(limiter.TryAcquire("forgot-password", "person@example.com"));
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.Parse("2026-01-01T00:00:00Z");
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan amount) => _now += amount;
    }
}
