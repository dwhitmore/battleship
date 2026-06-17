namespace Battleship.Models;

public readonly record struct Coordinate(int X, int Y)
{
    public override string ToString() => $"({X},{Y})";
}
