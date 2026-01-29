namespace CapstoneAvaloniaPacMan.Models;

/// <summary>
/// Game configuration constants.
/// </summary>
public static class GameConstants
{
    public const int CellSize = 20;
    public const int BoardWidth = 28;
    public const int BoardHeight = 31;
    public const int CanvasWidth = BoardWidth * CellSize;
    public const int CanvasHeight = BoardHeight * CellSize;

    public const int SmallDotScore = 10;
    public const int BigDotScore = 50;
    public const int InitialLives = 3;
    public const int GhostCount = 3;

    public const double PacManSpeed = 100.0; // pixels per second
    public const double GhostSpeed = 80.0;
    public const double GameTickMs = 16.67; // ~60 FPS
}
