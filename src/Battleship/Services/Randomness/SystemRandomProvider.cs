namespace Battleship.Services.Randomness;

/// <summary>
/// Non-deterministic RNG backed by the shared thread-safe <see cref="System.Random.Shared"/>.
/// </summary>
public sealed class SystemRandomProvider : IRandomProvider
{
    public int Next(int maxExclusive) => Random.Shared.Next(maxExclusive);

    public int Next(int minInclusive, int maxExclusive) => Random.Shared.Next(minInclusive, maxExclusive);
}
