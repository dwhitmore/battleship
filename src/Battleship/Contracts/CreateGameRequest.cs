namespace Battleship.Contracts;

public sealed record CreateGameRequest(
    int? BoardSize,
    IReadOnlyList<ShipDefinitionDto>? Fleet,
    bool? NoAdjacency,
    int? Seed);
