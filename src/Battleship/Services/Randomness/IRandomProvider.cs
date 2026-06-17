namespace Battleship.Services.Randomness;

public interface IRandomProvider
{
    int Next(int maxExclusive);

    int Next(int minInclusive, int maxExclusive);
}
