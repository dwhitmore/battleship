namespace Battleship.Models;

public sealed record ShipDefinition(string Name, int Length)
{
    public static IReadOnlyList<ShipDefinition> Standard { get; } = new[]
    {
        new ShipDefinition("Carrier", 5),
        new ShipDefinition("Battleship", 4),
        new ShipDefinition("Cruiser", 3),
        new ShipDefinition("Submarine", 3),
        new ShipDefinition("Destroyer", 2)
    };
}
