using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace EGX.Vision.Infrastructure.Auth;

public sealed class EmailRequestThrottler(TimeProvider timeProvider, ILogger<EmailRequestThrottler> logger)
{
    public const int Limit = 3;
    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
    private readonly ConcurrentDictionary<string, State> _states = new(StringComparer.Ordinal);

    public bool TryAcquire(string operation, string email)
    {
        var key = $"{operation}:{email.Trim().ToUpperInvariant()}";
        var state = _states.GetOrAdd(key, _ => new State());
        lock (state.Gate)
        {
            var cutoff = timeProvider.GetUtcNow() - Window;
            while (state.Requests.TryPeek(out var timestamp) && timestamp <= cutoff)
                state.Requests.Dequeue();
            if (state.Requests.Count >= Limit)
            {
                logger.LogWarning("Auth email request was throttled. Operation {Operation}; AccountKeyHash {AccountKeyHash}.", operation, Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(key))));
                return false;
            }
            state.Requests.Enqueue(timeProvider.GetUtcNow());
            return true;
        }
    }
    public void RemoveExpired()
    {
        var cutoff = timeProvider.GetUtcNow() - Window;
        foreach (var pair in _states)
        {
            lock (pair.Value.Gate)
            {
                while (pair.Value.Requests.TryPeek(out var time) && time <= cutoff)
                    pair.Value.Requests.Dequeue();
                if (pair.Value.Requests.Count == 0)
                    _states.TryRemove(pair);
            }
        }
    }
    private sealed class State
    {
        public object Gate { get; } = new();
        public Queue<DateTimeOffset> Requests { get; } = new();
    }
}
