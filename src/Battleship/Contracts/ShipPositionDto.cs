namespace Battleship.Contracts;

public sealed record ShipPositionDto(string Name, IReadOnlyList<int[]> Cells);
