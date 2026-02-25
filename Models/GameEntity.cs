using CommunityToolkit.Mvvm.ComponentModel;

namespace CapstoneAvaloniaPacMan.Models;

/// <summary>
/// Base class for game entities (PacMan, Ghosts).
/// </summary>
public abstract partial class GameEntity : ObservableObject
{
    [ObservableProperty]
    private double _x;

    [ObservableProperty]
    private double _y;

    [ObservableProperty]
    private Direction _currentDirection = Direction.None;

    public double Speed { get; protected set; }

    public int GridRow => (int)((Y + GameConstants.CellSize / 2) / GameConstants.CellSize);
    public int GridCol => (int)((X + GameConstants.CellSize / 2) / GameConstants.CellSize);

    protected GameEntity(double x, double y, double speed)
    {
        X = x;
        Y = y;
        Speed = speed;
    }

    /// <summary>
    /// Returns the next position based on direction and delta time.
    /// </summary>
    public (double nextX, double nextY) GetNextPosition(Direction direction, double deltaSeconds)
    {
        double distance = Speed * deltaSeconds;
        return direction switch
        {
            Direction.Up => (X, Y - distance),
            Direction.Down => (X, Y + distance),
            Direction.Left => (X - distance, Y),
            Direction.Right => (X + distance, Y),
            _ => (X, Y)
        };
    }

    public void MoveTo(double x, double y)
    {
        X = x;
        Y = y;
    }
}
