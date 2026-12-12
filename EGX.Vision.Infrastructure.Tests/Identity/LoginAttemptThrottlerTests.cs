using EGX.Vision.Infrastructure.Auth;
using Microsoft.Extensions.Logging.Abstractions;

namespace EGX.Vision.Infrastructure.Tests.Identity;

public sealed class LoginAttemptThrottlerTests
{
    [Fact]
    public void Failures_AcrossDifferentIps_TemporarilyBlockAccount_IncludingAdmins()
    {
        var clock = new ManualTimeProvider();
        var throttle = Create(clock);
        for (var i = 0; i < 3; i++) throttle.RecordFailure("admin@example.com", "10.0.0.1");
        for (var i = 0; i < 3; i++) throttle.RecordFailure("ADMIN@example.com", "10.0.0.2");
        for (var i = 0; i < 3; i++) throttle.RecordFailure("admin@example.com", "10.0.0.3");
        Assert.False(throttle.IsTemporarilyBlocked("admin@example.com"));
        throttle.RecordFailure("admin@example.com", "10.0.0.4");

        Assert.True(throttle.IsTemporarilyBlocked("ADMIN@example.com"));
        clock.Advance(LoginAttemptThrottler.FailureWindow + TimeSpan.FromSeconds(1));
        Assert.False(throttle.IsTemporarilyBlocked("admin@example.com"));
    }

    [Fact]
    public void OneIp_CannotContributeMoreThanThreeFailuresToAccountLimit()
    {
        var throttle = Create(new ManualTimeProvider());
        for (var i = 0; i < 20; i++) throttle.RecordFailure("person@example.com", "192.0.2.10");

        Assert.False(throttle.IsTemporarilyBlocked("person@example.com"));
        throttle.RecordFailure("person@example.com", "192.0.2.11");
        throttle.RecordFailure("person@example.com", "192.0.2.12");
        throttle.RecordFailure("person@example.com", "192.0.2.13");
        throttle.RecordFailure("person@example.com", "192.0.2.14");
        for (var i = 14; i <= 20; i++)
            throttle.RecordFailure("person@example.com", $"192.0.2.{i}");

        Assert.True(throttle.IsTemporarilyBlocked("person@example.com"));
    }

    [Fact]
    public void SuccessfulLogin_ClearsAccountWideFailures()
    {
        var throttle = Create(new ManualTimeProvider());
        for (var i = 0; i < 3; i++) throttle.RecordFailure("person@example.com", $"192.0.2.{i}");

        throttle.RecordSuccess("PERSON@example.com");

        Assert.False(throttle.IsTemporarilyBlocked("person@example.com"));
        Assert.Equal(TimeSpan.Zero, throttle.GetDelay("person@example.com", 250, 5000));
    }

    private static LoginAttemptThrottler Create(TimeProvider clock) =>
        new(NullLogger<LoginAttemptThrottler>.Instance, clock);

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.Parse("2026-01-01T00:00:00Z");
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan amount) => _now += amount;
    }
}
