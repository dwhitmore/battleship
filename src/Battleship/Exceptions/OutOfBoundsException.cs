using Battleship.Models;

namespace Battleship.Exceptions;

public sealed class OutOfBoundsException : DomainException
{
    public Coordinate Coordinate { get; }

    public int BoardSize { get; }

    public OutOfBoundsException(Coordinate c, int boardSize)
        : base($"Coordinate {c} is out of bounds for a {boardSize}x{boardSize} board.")
    {
        Coordinate = c;
        BoardSize = boardSize;
    }
}
