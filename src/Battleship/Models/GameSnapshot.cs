namespace Battleship.Models;

/// <summary>
/// Immutable, lock-safe view of public game state produced by <see cref="Game.GetSnapshot"/>.
/// </summary>
public sealed record GameSnapshot(
    Guid Id,
    int BoardSize,
    int ShipsRemaining,
    int ShotsFired,
    bool IsWon,
    IReadOnlyList<ShotRecord> Shots,
    IReadOnlyList<string> SunkShips,
    IReadOnlyList<ShipPlacement>? Ships);
