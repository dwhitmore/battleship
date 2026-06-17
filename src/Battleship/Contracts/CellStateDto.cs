using Battleship.Models.Enums;

namespace Battleship.Contracts;

public sealed record CellStateDto(int X, int Y, ShotOutcome Outcome, string? SunkShipName);
