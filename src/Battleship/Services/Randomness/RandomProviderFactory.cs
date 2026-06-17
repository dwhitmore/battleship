namespace Battleship.Services.Randomness;

public interface IRandomProviderFactory
{
    IRandomProvider Create(int? seed);
}

/// <summary>
/// Picks a seeded (deterministic) or system (random) provider based on whether a seed was supplied.
/// </summary>
public sealed class RandomProviderFactory : IRandomProviderFactory
{
    public IRandomProvider Create(int? seed) =>
        seed.HasValue ? new SeededRandomProvider(seed.Value) : new SystemRandomProvider();
}
