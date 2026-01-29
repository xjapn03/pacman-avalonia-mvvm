using System;
using Avalonia.Media;

namespace CapstoneAvaloniaPacMan.Models;

/// <summary>
/// Ghost enemy entity with random movement.
/// </summary>
public partial class Ghost : GameEntity
{
    private static readonly Random _random = new();
    private double _directionChangeTimer;
    private const double DirectionChangeInterval = 2.0; // seconds

    public IBrush Color { get; }
    public string Name { get; }

    public Ghost(string name, IBrush color, double x, double y) 
        : base(x, y, GameConstants.GhostSpeed)
    {
        Name = name;
        Color = color;
        PickRandomDirection();
    }

    /// <summary>
    /// Updates ghost with random movement pattern.
    /// </summary>
    public void UpdateRandomMovement(double deltaSeconds)
    {
        _directionChangeTimer += deltaSeconds;
        if (_directionChangeTimer >= DirectionChangeInterval)
        {
            _directionChangeTimer = 0;
            PickRandomDirection();
        }
    }

    public void PickRandomDirection()
    {
        var directions = new[] { Direction.Up, Direction.Down, Direction.Left, Direction.Right };
        CurrentDirection = directions[_random.Next(directions.Length)];
    }

    /// <summary>
    /// Resets ghost to spawn position.
    /// </summary>
    public void Reset(double x, double y)
    {
        X = x;
        Y = y;
        _directionChangeTimer = 0;
        PickRandomDirection();
    }
}
