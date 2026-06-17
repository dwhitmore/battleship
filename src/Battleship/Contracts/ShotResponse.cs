using Battleship.Models.Enums;

namespace Battleship.Contracts;

public sealed record ShotResponse(
    ShotOutcome Outcome,
    string? SunkShipName,
    int ShotsFired,
    int ShipsRemaining,
    bool IsWon,
    bool AlreadyShot,
    IReadOnlyList<string> ShipsSunkSoFar);
