namespace Battleship.Exceptions;

/// <summary>
/// Base type for expected, client-correctable errors that map to 4xx responses.
/// </summary>
public class DomainException : Exception
{
    protected DomainException(string message) : base(message) { }
}
