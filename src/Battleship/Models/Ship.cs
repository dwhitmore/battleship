namespace Battleship.Models;

public sealed class Ship
{
    private readonly HashSet<Coordinate> _cells;

    private readonly HashSet<Coordinate> _hits = new();

    public string Name { get; }

    public IReadOnlySet<Coordinate> Cells => _cells;

    public bool IsSunk => _hits.Count == _cells.Count;

    public Ship(string name, IEnumerable<Coordinate> cells)
    {
        Name = name;

        _cells = new HashSet<Coordinate>(cells);
        if (_cells.Count == 0)
            throw new ArgumentException("Ship must occupy at least one cell.", nameof(cells));
    }

    internal bool RegisterHit(Coordinate c)
    {
        if (!_cells.Contains(c)) return false;

        _hits.Add(c);

        return true;
    }
}
