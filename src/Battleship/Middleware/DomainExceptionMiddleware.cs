using Battleship.Exceptions;
using Microsoft.AspNetCore.Mvc;

namespace Battleship.Middleware;

/// <summary>
/// Simple translation of domain exceptions into ProblemDetails responses.
/// Also turns any unhandled exception into a clean 500 and logged.
/// </summary>
public sealed class DomainExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<DomainExceptionMiddleware> _logger;

    public DomainExceptionMiddleware(RequestDelegate next, ILogger<DomainExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (GameNotFoundException ex)
        {
            await Write(ctx, StatusCodes.Status404NotFound, "game_not_found", ex.Message);
        }
        catch (OutOfBoundsException ex)
        {
            await Write(ctx, StatusCodes.Status400BadRequest, "out_of_bounds", ex.Message);
        }
        catch (GameAlreadyWonException ex)
        {
            await Write(ctx, StatusCodes.Status400BadRequest, "game_already_won", ex.Message);
        }
        catch (InvalidGameOptionsException ex)
        {
            await Write(ctx, StatusCodes.Status400BadRequest, "invalid_game_options", ex.Message);
        }
        catch (DomainException ex)
        {
            await Write(ctx, StatusCodes.Status400BadRequest, "domain_error", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception processing {Method} {Path}", ctx.Request.Method, ctx.Request.Path);
            await Write(ctx, StatusCodes.Status500InternalServerError, "internal_error", "An unexpected error occurred.");
        }
    }

    private static Task Write(HttpContext ctx, int status, string code, string message)
    {
        if (ctx.Response.HasStarted)
            return Task.CompletedTask;

        ctx.Response.StatusCode = status;
        var problem = new ProblemDetails
        {
            Status = status,
            Title = code,
            Detail = message,
        };
        return ctx.Response.WriteAsJsonAsync(problem);
    }
}
