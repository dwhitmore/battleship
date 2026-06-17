using Battleship.Models;

namespace Battleship.Contracts;

public sealed record ShipDefinitionDto(string Name, int Length)
{
    public ShipDefinition ToDomain() => new(Name, Length);
}
