using Battleship.Models.Enums;

namespace Battleship.Models;

/// <summary>
/// A resolved shot at a cell, retained for game-state rehydration.
/// </summary>
public sealed record ShotRecord(Coordinate Coordinate, ShotOutcome Outcome, string? SunkShipName);
