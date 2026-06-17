using Battleship.Models.Enums;

namespace Battleship.Models;

/// <summary>
/// Outcome of a single <see cref="Game.FireShot"/> call
/// </summary>
public sealed record ShotResult(
    ShotOutcome Outcome,
    string? SunkShipName,
    int ShotsFired,
    int ShipsRemaining,
    bool IsWon,
    bool AlreadyShot,
    bool JustWon,
    IReadOnlyList<string> SunkShipsSoFar);
