namespace Battleship.Services.Randomness;

/// <summary>
/// Deterministic RNG seeded with a fixed value — used for reproducible placement and tests.
/// </summary>
public sealed class SeededRandomProvider : IRandomProvider
{
    private readonly Random _random;

    public SeededRandomProvider(int seed) => _random = new Random(seed);

    public int Next(int maxExclusive) => _random.Next(maxExclusive);

    public int Next(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);
}
