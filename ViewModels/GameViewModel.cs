using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CapstoneAvaloniaPacMan.Models;
using CapstoneAvaloniaPacMan.Services;

namespace CapstoneAvaloniaPacMan.ViewModels;

/// <summary>
/// Custom delegate for handling score change notifications.
/// </summary>
public delegate void ScoreChangedHandler(int oldScore, int newScore);

/// <summary>
/// ViewModel for the main game screen with all game logic.
/// </summary>
public partial class GameViewModel : ViewModelBase
{
    private readonly SoundService _soundService;
    private readonly ScoreService _scoreService;
    private readonly Action<string> _navigateAction;
    private readonly DispatcherTimer _gameTimer;
    private readonly ScoreChangedHandler _onScoreChanged;
    private readonly GameEventNotifier _eventNotifier;

    private DateTime _lastUpdate;

    [ObservableProperty]
    private int _score;

    [ObservableProperty]
    private int _lives;

    [ObservableProperty]
    private GameStatus _gameStatus = GameStatus.Playing;

    [ObservableProperty]
    private string _statusMessage = "";

    [ObservableProperty]
    private bool _showScoreInputDialog = false;

    // Custom events for game state notifications
    /// <summary>
    /// Raised when Pac-Man eats a dot. Carries the score value of the dot eaten.
    /// </summary>
    public event EventHandler<int>? DotEaten;

    /// <summary>
    /// Raised when Pac-Man loses a life. Carries the remaining lives count.
    /// </summary>
    public event EventHandler<int>? LivesChanged;

    /// <summary>
    /// Raised when the game status changes (Playing, GameOver, Won).
    /// </summary>
    public event EventHandler<GameStatus>? GameStatusChanged;

    public GameMap Map { get; }
    public PacMan PacMan { get; }
    public ObservableCollection<Ghost> Ghosts { get; } = [];

    public int CanvasWidth => GameConstants.CanvasWidth;
    public int CanvasHeight => GameConstants.CanvasHeight;

    private int _lastCherryScoreThreshold = 0;
    private const int CherryScoreInterval = 1000;
    private const int MaxLives = GameConstants.InitialLives + 2;

    public GameViewModel(SoundService soundService, ScoreService scoreService, Action<string> navigateAction)
    {
        _soundService = soundService;
        _scoreService = scoreService;
        _navigateAction = navigateAction;
        _onScoreChanged = (oldScore, newScore) =>
            Console.WriteLine($"[ScoreChanged] {oldScore} -> {newScore} (+{newScore - oldScore})");

        // Initialize Observer pattern: create notifier and subscribe logger
        _eventNotifier = new GameEventNotifier();
        _eventNotifier.Subscribe(new GameLogger());

        Map = new GameMap();
        
        var spawn = Map.PacManSpawn;
        PacMan = new PacMan(spawn.col * GameConstants.CellSize, spawn.row * GameConstants.CellSize);

        InitializeGhosts();

        Lives = GameConstants.InitialLives;
        Score = 0;
        _lastCherryScoreThreshold = 0;

        _gameTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(GameConstants.GameTickMs)
        };
        _gameTimer.Tick += GameLoop;
        _lastUpdate = DateTime.Now;
        _gameTimer.Start();
        
        // Play start sound when game begins
        _soundService.PlayStart();
    }

    private void InitializeGhosts()
    {
        var ghostData = new (string name, IBrush color)[]
        {
            ("Blinky", Brushes.Red),
            ("Pinky", Brushes.Pink),
            ("Inky", Brushes.Cyan)
        };

        var spawnsArray = Map.GhostSpawns.ToArray();
        for (int i = 0; i < Math.Min(ghostData.Length, spawnsArray.Length); i++)
        {
            var ghost = new Ghost(
                ghostData[i].name,
                ghostData[i].color,
                spawnsArray[i].col * GameConstants.CellSize,
                spawnsArray[i].row * GameConstants.CellSize
            );
            Ghosts.Add(ghost);
        }
    }

    private void GameLoop(object? sender, EventArgs e)
    {
        if (GameStatus != GameStatus.Playing) return;

        var now = DateTime.Now;
        double deltaSeconds = (now - _lastUpdate).TotalSeconds;
        _lastUpdate = now;

        // Cap delta to avoid large jumps
        deltaSeconds = Math.Min(deltaSeconds, 0.1);

        UpdatePacMan(deltaSeconds);
        UpdateGhosts(deltaSeconds);
        CheckDotCollision();
        CheckCherrySpawn();
        CheckCherryCollision();
        CheckGhostCollision();
        CheckWinCondition();
    }

    private void UpdatePacMan(double deltaSeconds)
    {
        // Try to change to next direction if possible
        if (PacMan.NextDirection != Direction.None && 
            PacMan.NextDirection != PacMan.CurrentDirection)
        {
            if (Map.CanMove(PacMan.X, PacMan.Y, PacMan.NextDirection))
            {
                // Snap to grid for clean direction change
                SnapToGridAxis(PacMan, PacMan.NextDirection);
                PacMan.CurrentDirection = PacMan.NextDirection;
            }
        }

        // Move in current direction
        if (PacMan.CurrentDirection != Direction.None)
        {
            var (nextX, nextY) = PacMan.GetNextPosition(PacMan.CurrentDirection, deltaSeconds);
            
            // Check if we can move to the new position
            if (Map.CanMoveToPosition(nextX, nextY, PacMan.CurrentDirection))
            {
                PacMan.MoveTo(nextX, nextY);
                HandleTunnelWrap(PacMan);
            }
            else
            {
                // Stop at the wall edge, aligned to grid
                StopAtWall(PacMan, PacMan.CurrentDirection);
            }
        }
    }

    private void UpdateGhosts(double deltaSeconds)
    {
        foreach (var ghost in Ghosts)
        {
            ghost.UpdateRandomMovement(deltaSeconds);

            var (nextX, nextY) = ghost.GetNextPosition(ghost.CurrentDirection, deltaSeconds);
            
            // Use the same collision logic as Pac-Man
            if (Map.CanMoveToPositionForGhost(nextX, nextY))
            {
                ghost.MoveTo(nextX, nextY);
                HandleTunnelWrap(ghost);
            }
            else
            {
                // Hit a wall, pick new direction
                SnapToGridCenter(ghost);
                ghost.PickRandomDirection();
            }
        }
    }

    /// <summary>
    /// Snaps entity to grid on the axis perpendicular to movement direction.
    /// </summary>
    private static void SnapToGridAxis(GameEntity entity, Direction direction)
    {
        int cellSize = GameConstants.CellSize;
        
        if (direction == Direction.Up || direction == Direction.Down)
        {
            entity.MoveTo(
                Math.Round(entity.X / cellSize) * cellSize,
                entity.Y
            );
        }
        else
        {
            entity.MoveTo(
                entity.X,
                Math.Round(entity.Y / cellSize) * cellSize
            );
        }
    }

    /// <summary>
    /// Snaps entity to the center of current cell.
    /// </summary>
    private static void SnapToGridCenter(GameEntity entity)
    {
        int cellSize = GameConstants.CellSize;
        entity.MoveTo(
            Math.Round(entity.X / cellSize) * cellSize,
            Math.Round(entity.Y / cellSize) * cellSize
        );
    }

    /// <summary>
    /// Stops entity at wall edge, aligned to grid.
    /// </summary>
    private static void StopAtWall(GameEntity entity, Direction direction)
    {
        int cellSize = GameConstants.CellSize;
        
        switch (direction)
        {
            case Direction.Up:
                entity.MoveTo(entity.X, Math.Ceiling(entity.Y / cellSize) * cellSize);
                break;
            case Direction.Down:
                entity.MoveTo(entity.X, Math.Floor(entity.Y / cellSize) * cellSize);
                break;
            case Direction.Left:
                entity.MoveTo(Math.Ceiling(entity.X / cellSize) * cellSize, entity.Y);
                break;
            case Direction.Right:
                entity.MoveTo(Math.Floor(entity.X / cellSize) * cellSize, entity.Y);
                break;
        }
    }

    private static void HandleTunnelWrap(GameEntity entity)
    {
        int cellSize = GameConstants.CellSize;
        int tunnelRow = 14; // Tunnel row
        int leftCol = 0;
        int rightCol = GameConstants.BoardWidth - 1;

        int row = (int)Math.Round(entity.Y / cellSize);
        int col = (int)Math.Round(entity.X / cellSize);

        // Tunnel wrap logic for both directions
        if (row == tunnelRow)
        {
            // If at left edge and moving left, wrap to right
            if (col == leftCol && entity is PacMan pac && pac.CurrentDirection == Direction.Left)
            {
                entity.MoveTo(rightCol * cellSize, entity.Y);
                return;
            }
            // If at right edge and moving right, wrap to left
            if (col == rightCol && entity is PacMan pac2 && pac2.CurrentDirection == Direction.Right)
            {
                entity.MoveTo(leftCol * cellSize, entity.Y);
                return;
            }
            // Fallback: if out of bounds (for ghosts or other entities)
            if (entity.X < -cellSize)
                entity.MoveTo(rightCol * cellSize, entity.Y);
            else if (entity.X > GameConstants.CanvasWidth)
                entity.MoveTo(leftCol * cellSize, entity.Y);
        }
        else
        {
            // Classic wrap for other rows
            if (entity.X < -cellSize)
                entity.MoveTo(GameConstants.CanvasWidth, entity.Y);
            else if (entity.X > GameConstants.CanvasWidth)
                entity.MoveTo(-cellSize, entity.Y);
        }
    }

    private void CheckDotCollision()
    {
        int row = PacMan.GridRow;
        int col = PacMan.GridCol;
        var cell = Map.GetCell(row, col);

        if (cell == CellType.SmallDot)
        {
            Map.SetCell(row, col, CellType.Empty);
            Score += GameConstants.SmallDotScore;
            _soundService.PlayEatDot();
            DotEaten?.Invoke(this, GameConstants.SmallDotScore);
        }
        else if (cell == CellType.BigDot)
        {
            Map.SetCell(row, col, CellType.Empty);
            Score += GameConstants.BigDotScore;
            _soundService.PlayEatBigDot();
            DotEaten?.Invoke(this, GameConstants.BigDotScore);
        }
    }

    private void CheckCherrySpawn()
    {
        // Spawn cherry every CherryScoreInterval points, if not already present
        if (Score / CherryScoreInterval > _lastCherryScoreThreshold / CherryScoreInterval && !Map.HasCherry)
        {
            bool placed = Map.PlaceCherryRandomly();
            if (placed)
            {
                _lastCherryScoreThreshold = (Score / CherryScoreInterval) * CherryScoreInterval;
            }
        }
    }

    private void CheckCherryCollision()
    {
        var cherryPos = Map.GetCherryPosition();
        if (cherryPos.HasValue)
        {
            int row = PacMan.GridRow;
            int col = PacMan.GridCol;
            if (row == cherryPos.Value.row && col == cherryPos.Value.col)
            {
                Map.RemoveCherry();
                if (Lives < MaxLives)
                {
                    Lives++;
                }
                Score += 200;
                _soundService.PlayEatCherry();
            }
        }
    }

    /// <summary>
    /// Uses LINQ Any to detect ghost collision instead of manual foreach loop.
    /// </summary>
    private void CheckGhostCollision()
    {
        const double collisionDistance = GameConstants.CellSize * 0.8;

        bool collided = Ghosts.Any(ghost =>
        {
            double dx = PacMan.X - ghost.X;
            double dy = PacMan.Y - ghost.Y;
            return Math.Sqrt(dx * dx + dy * dy) < collisionDistance;
        });

        if (collided)
        {
            HandlePacManDeath();
        }
    }

    private void HandlePacManDeath()
    {
        Lives--;
        _soundService.PlayDeath();
        LivesChanged?.Invoke(this, Lives);
        _eventNotifier.NotifyLifeLost(Lives);

        if (Lives <= 0)
        {
            GameOver();
        }
        else
        {
            ResetPositions();
        }
    }

    private void ResetPositions()
    {
        var pacSpawn = Map.PacManSpawn;
        PacMan.Reset(pacSpawn.col * GameConstants.CellSize, pacSpawn.row * GameConstants.CellSize);

        var ghostSpawnsArray = Map.GhostSpawns.ToArray();
        for (int i = 0; i < Ghosts.Count && i < ghostSpawnsArray.Length; i++)
        {
            Ghosts[i].Reset(
                ghostSpawnsArray[i].col * GameConstants.CellSize,
                ghostSpawnsArray[i].row * GameConstants.CellSize
            );
        }
    }

    private void CheckWinCondition()
    {
        if (Map.CountRemainingDots() == 0)
        {
            GameStatus = GameStatus.Won;
            StatusMessage = "GANASTE!";
            _gameTimer.Stop();
            GameStatusChanged?.Invoke(this, GameStatus.Won);
            _eventNotifier.NotifyGameWon(Score);

            Console.WriteLine("[GameViewModel] Game Won! Score: {0}", Score);

            // Check if score qualifies for top 5
            _ = Task.Run(async () =>
            {
                try
                {
                    var scores = await _scoreService.LoadScoresAsync();

                    // Check if score qualifies for top 5
                    bool qualifiesForTop5 = scores.Count < 5 || Score > scores.OrderByDescending(s => s.Score).Last().Score;

                    if (qualifiesForTop5)
                    {
                        Console.WriteLine("[GameViewModel] Score qualifies for top 5!");
                        Dispatcher.UIThread.Post(() => ShowScoreInputDialog = true);
                    }
                    else
                    {
                        // Score doesn't qualify, just save without prompting for name
                        await SaveScore("PLAYER");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[GameViewModel] Error checking top 5: {ex.Message}");
                    Dispatcher.UIThread.Post(() => ShowScoreInputDialog = false);
                }
            });
        }
    }

    private void GameOver()
    {
        GameStatus = GameStatus.GameOver;
        StatusMessage = "GAME OVER";
        _gameTimer.Stop();
        _soundService.PlayGameOver();
        GameStatusChanged?.Invoke(this, GameStatus.GameOver);
        _eventNotifier.NotifyGameOver(Score);

        Console.WriteLine("[GameViewModel] Game Over! Score: {0}", Score);

        // Check if score qualifies for top 5
        _ = Task.Run(async () =>
        {
            try
            {
                var scores = await _scoreService.LoadScoresAsync();

                // Check if score qualifies for top 5
                bool qualifiesForTop5 = scores.Count < 5 || Score > scores.OrderByDescending(s => s.Score).Last().Score;

                if (qualifiesForTop5)
                {
                    Console.WriteLine("[GameViewModel] Score qualifies for top 5!");
                    Dispatcher.UIThread.Post(() => ShowScoreInputDialog = true);
                }
                else
                {
                    // Score doesn't qualify, just save without prompting for name
                    await SaveScore("PLAYER");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GameViewModel] Error checking top 5: {ex.Message}");
                Dispatcher.UIThread.Post(() => ShowScoreInputDialog = false);
            }
        });
    }

    public void HandleKeyDown(Direction direction)
    {
        if (GameStatus == GameStatus.Playing)
        {
            PacMan.NextDirection = direction;
        }
    }

    /// <summary>
    /// Saves a score with the given player name to the top 5 list.
    /// </summary>
    private async Task SaveScore(string playerName)
    {
        try
        {
            var scoreEntry = new ScoreEntry(playerName, Score);
            var scores = await _scoreService.LoadScoresAsync();
            scores.Add(scoreEntry);
            scores = scores.OrderByDescending(s => s.Score).Take(5).ToList();
            await _scoreService.SaveScoresAsync(scores);

            Console.WriteLine($"[GameViewModel] Score saved for {playerName}: {Score}");

            // Hide the dialog
            ShowScoreInputDialog = false;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[GameViewModel] Error saving score: {ex.Message}");
        }
    }

    /// <summary>
    /// Called when the user submits a name from the score input dialog.
    /// </summary>
    public void OnScoreNameSubmitted(string playerName)
    {
        Console.WriteLine($"[GameViewModel] Score name submitted: {playerName}");
        _ = SaveScore(playerName);
    }

    [RelayCommand]
    private void Restart()
    {
        Map.Reset();
        Score = 0;
        Lives = GameConstants.InitialLives;
        GameStatus = GameStatus.Playing;
        StatusMessage = "";
        ResetPositions();
        _lastUpdate = DateTime.Now;
        _gameTimer.Start();
        
        // Play start sound when game restarts
        _soundService.PlayStart();
        GameStatusChanged?.Invoke(this, GameStatus.Playing);
    }

    [RelayCommand]
    private void GoToMenu()
    {
        _gameTimer.Stop();
        _navigateAction("Menu");
        Console.WriteLine("[GameViewModel] Navigating to Menu");
    }

    /// <summary>
    /// Internal method to navigate to scoreboard when game ends.
    /// </summary>
    [RelayCommand]
    private void GoToScoreBoard()
    {
        _gameTimer.Stop();
        _navigateAction("ScoreBoard");
        Console.WriteLine("[GameViewModel] Navigating to ScoreBoard");
    }

    public void Cleanup()
    {
        _gameTimer.Stop();
    }

    /// <summary>
    /// Called automatically by the source-generated Score property setter.
    /// Invokes the custom ScoreChangedHandler delegate and notifies observers.
    /// </summary>
    partial void OnScoreChanged(int oldValue, int newValue)
    {
        _onScoreChanged?.Invoke(oldValue, newValue);
        _eventNotifier.NotifyScoreChanged(newValue);
    }
}
