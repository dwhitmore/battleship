namespace Battleship.Models;

/// <summary>
/// A ship's name and the cells it occupies.
/// </summary>
public sealed record ShipPlacement(string Name, IReadOnlyList<Coordinate> Cells);
