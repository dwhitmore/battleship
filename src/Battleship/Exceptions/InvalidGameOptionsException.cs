namespace Battleship.Exceptions;

/// <summary>
/// Raised when game-creation options are invalid (e.g. board too small, a ship
/// longer than the board, or a fleet too dense to place). Surfaces as a 400.
/// </summary>
public sealed class InvalidGameOptionsException : DomainException
{
    public InvalidGameOptionsException(string message) : base(message) { }
}
