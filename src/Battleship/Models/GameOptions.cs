namespace Battleship.Models;

public sealed record GameOptions(
    int BoardSize = 10,
    IReadOnlyList<ShipDefinition>? Fleet = null,
    bool NoAdjacency = false)
{
    public IReadOnlyList<ShipDefinition> EffectiveFleet => Fleet ?? ShipDefinition.Standard;
}
