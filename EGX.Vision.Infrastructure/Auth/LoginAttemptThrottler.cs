using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

namespace EGX.Vision.Infrastructure.Auth;

public sealed class LoginAttemptThrottler
{
    public const int AccountFailureLimit = 10;
    public const int PerIpFailureLimit = 3;
    public static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(15);

    private readonly ConcurrentDictionary<string, AccountState> _accounts = new();
    private readonly ConcurrentDictionary<string, byte> _inFlight = new();
    private readonly ILogger<LoginAttemptThrottler> _logger;
    private readonly TimeProvider _timeProvider;

    public LoginAttemptThrottler(ILogger<LoginAttemptThrottler> logger, TimeProvider timeProvider)
    {
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public bool IsTemporarilyBlocked(string account)
    {
        var key = NormalizeAccount(account);
        if (!_accounts.TryGetValue(key, out var state)) return false;
        lock (state.Gate)
        {
            Prune(state);
            if (state.Failures.Count < AccountFailureLimit) return false;
            var blockedUntil = state.Failures.Peek().At + FailureWindow;
            if (_timeProvider.GetUtcNow() < blockedUntil) return true;
            Prune(state);
            return state.Failures.Count >= AccountFailureLimit;
        }
    }

    public TimeSpan GetDelay(string account, int baseDelayMilliseconds, int maxDelayMilliseconds)
    {
        if (!_accounts.TryGetValue(NormalizeAccount(account), out var state)) return TimeSpan.Zero;
        lock (state.Gate)
        {
            Prune(state);
            var exponent = Math.Clamp(state.Failures.Count, 0, 8);
            var delay = Math.Min((long)maxDelayMilliseconds, (long)baseDelayMilliseconds << exponent);
            return TimeSpan.FromMilliseconds(delay);
        }
    }

    public void RecordFailure(string account, string? ipAddress)
    {
        var normalizedAccount = NormalizeAccount(account);
        var ipHash = Hash(ipAddress ?? "unknown");
        var state = _accounts.GetOrAdd(normalizedAccount, _ => new AccountState());
        int accountFailures;
        bool counted;
        lock (state.Gate)
        {
            Prune(state);
            var ipCount = state.Failures.Count(failure => failure.IpHash == ipHash);
            counted = ipCount < PerIpFailureLimit;
            if (counted)
                state.Failures.Enqueue(new Attempt(_timeProvider.GetUtcNow(), ipHash));
            accountFailures = state.Failures.Count;
        }
        _logger.LogWarning(
            "Login failed. Account hash {AccountHash}; IP hash {IpHash}; Account failures {AccountFailures}; counted {Counted}.",
            Hash(normalizedAccount), ipHash, accountFailures, counted);
    }

    public void RecordSuccess(string account)
    {
        _accounts.TryRemove(NormalizeAccount(account), out _);
    }

    public Task<bool> TryAcquireAsync(string account, CancellationToken cancellationToken) =>
      Task.FromResult(_inFlight.TryAdd(NormalizeAccount(account), 0));

    public void Release(string account) =>
        _inFlight.TryRemove(NormalizeAccount(account), out _);

    public void RemoveExpired()
    {
        foreach (var pair in _accounts)
        {
            lock (pair.Value.Gate)
            {
                Prune(pair.Value);
                if (pair.Value.Failures.Count == 0)
                    _accounts.TryRemove(pair);
            }
        }
    }

    private void Prune(AccountState state)
    {
        var cutoff = _timeProvider.GetUtcNow() - FailureWindow;
        while (state.Failures.TryPeek(out var oldest) && oldest.At <= cutoff)
            state.Failures.Dequeue();
    }

    private static string NormalizeAccount(string account) => account.Trim().ToUpperInvariant();

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private sealed class AccountState
    {
        public object Gate { get; } = new();
        public Queue<Attempt> Failures { get; } = new();
    }

    private sealed record Attempt(DateTimeOffset At, string IpHash);
}
