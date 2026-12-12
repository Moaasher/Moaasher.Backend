using System.Text.Json.Serialization;

namespace EGX.Vision.Application.Common.Interfaces;

public sealed record TokenPair(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt)
{
    [JsonIgnore]
    public DateTimeOffset SessionExpiresAt { get; init; }
}
