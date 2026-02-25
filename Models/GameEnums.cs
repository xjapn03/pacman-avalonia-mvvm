namespace CapstoneAvaloniaPacMan.Models;

/// <summary>
/// Types of cells in the game board.
/// </summary>
public enum CellType
{
    Empty,
    Wall,
    SmallDot,
    BigDot,
    GhostHouse,
    Cherry
}

/// <summary>
/// Movement directions.
/// </summary>
public enum Direction
{
    None,
    Up,
    Down,
    Left,
    Right
}

/// <summary>
/// Current state of the game.
/// </summary>
public enum GameStatus
{
    Playing,
    Paused,
    GameOver,
    Won
}
