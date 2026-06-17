namespace Battleship.Contracts;

public sealed record GameStateResponse(
    Guid GameId,
    int BoardSize,
    int ShipsRemaining,
    int ShotsFired,
    bool IsWon,
    IReadOnlyList<CellStateDto> Shots,
    IReadOnlyList<string> SunkShips,
    IReadOnlyList<ShipPositionDto>? Ships);
