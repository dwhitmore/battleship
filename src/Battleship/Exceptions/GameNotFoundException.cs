namespace Battleship.Exceptions;

public sealed class GameNotFoundException : DomainException
{
    public Guid GameId { get; }

    public GameNotFoundException(Guid id) : base($"Game {id} was not found.")
    {
        GameId = id;
    }
}
