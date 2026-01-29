namespace CapstoneAvaloniaPacMan.Models;

/// <summary>
/// PacMan player entity.
/// </summary>
public partial class PacMan : GameEntity
{
    public Direction NextDirection { get; set; } = Direction.None;

    public PacMan(double x, double y) 
        : base(x, y, GameConstants.PacManSpeed)
    {
    }

    /// <summary>
    /// Resets PacMan to spawn position.
    /// </summary>
    public void Reset(double x, double y)
    {
        X = x;
        Y = y;
        CurrentDirection = Direction.None;
        NextDirection = Direction.None;
    }
}
