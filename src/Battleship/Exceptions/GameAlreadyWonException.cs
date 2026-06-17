namespace Battleship.Exceptions;

public sealed class GameAlreadyWonException : DomainException
{
    public Guid GameId { get; }

    public GameAlreadyWonException(Guid id)
        : base($"Game {id} is already won; no further shots allowed.")
    {
        GameId = id;
    }
}
