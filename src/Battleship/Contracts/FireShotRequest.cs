using System.ComponentModel.DataAnnotations;

namespace Battleship.Contracts;

public sealed record FireShotRequest([Required] int? X, [Required] int? Y);
