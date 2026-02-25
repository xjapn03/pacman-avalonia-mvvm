using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CapstoneAvaloniaPacMan.Models;
using CapstoneAvaloniaPacMan.ViewModels;

namespace CapstoneAvaloniaPacMan.Views;

public partial class GameView : UserControl
{
    private GameViewModel? _viewModel;
    private readonly DispatcherTimer _renderTimer;
    private ScoreInputDialog? _scoreInputDialog;

    // Cached shapes for rendering
    private readonly Dictionary<(int row, int col), Control> _wallShapes = [];
    private readonly Dictionary<(int row, int col), Control> _dotShapes = [];
    private Image? _pacmanImage;
    private readonly List<Control> _ghostImages = [];
    private Image? _cherryImage;

    // Sprite assets
    private readonly Dictionary<string, Bitmap> _sprites = [];
    private int _pacmanAnimFrame = 0;
    private int _animCounter = 0;
    private const int AnimFrameDelay = 5;
    private Direction _lastPacmanDirection = Direction.Right;

    public GameView()
    {
        InitializeComponent();

        // Load sprites on a background thread to avoid blocking the UI
        Task.Run(() => LoadSpritesInBackground());

        _renderTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        _renderTimer.Tick += RenderGame;

        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>
    /// Waits for sprites to be loaded with a timeout to avoid deadlocks.
    /// </summary>
    private async Task WaitForSpritesAsync(int timeoutMs = 5000)
    {
        var startTime = DateTime.Now;
        while (_sprites.Count == 0 && (DateTime.Now - startTime).TotalMilliseconds < timeoutMs)
        {
            await Task.Delay(10);
        }

        if (_sprites.Count == 0)
        {
            Console.WriteLine("[GameView] Warning: Sprites not loaded within timeout. Continuing anyway.");
        }
    }



    private static Bitmap? LoadBitmapAsset(string assetPath)
    {
        try
        {
            // Load using AssetLoader from Avalonia.Platform.Storage (Avalonia 11+)
            var uri = new Uri($"avares://CapstoneAvaloniaPacMan/{assetPath}");
            using var stream = System.Reflection.Assembly.GetExecutingAssembly()
                .GetManifestResourceStream($"CapstoneAvaloniaPacMan.{assetPath.Replace('/', '.')}");
            if (stream != null)
            {
                Console.WriteLine($"[AssetLoader] Loaded from embedded resources: {assetPath}");
                return new Bitmap(stream);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AssetLoader] Exception loading embedded resource '{assetPath}': {ex.Message}");
        }

        // Fallback: try loading from file system
        try
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string fullPath = System.IO.Path.Combine(baseDir, assetPath);
            if (File.Exists(fullPath))
            {
                Console.WriteLine($"[AssetLoader] Loaded from file system: {fullPath}");
                return new Bitmap(fullPath);
            }
            else
            {
                Console.WriteLine($"[AssetLoader] File not found: {fullPath}");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[AssetLoader] Exception loading from file system '{assetPath}': {ex.Message}");
        }

        Console.WriteLine($"[AssetLoader] FAILED to load asset: {assetPath}");
        return null;
    }

    /// <summary>
    /// Loads all sprite bitmaps on a background thread and marshals them to the UI thread.
    /// Demonstrates use of Task.Run for off-thread work and Dispatcher for thread marshaling.
    /// </summary>
    private void LoadSpritesInBackground()
    {
        Console.WriteLine("[SpriteLoader] Starting background sprite load...");
        var loadedSprites = new Dictionary<string, Bitmap>();

        // Load Pac-Man sprites for each direction
        string[] directions = ["up", "down", "left", "right"];
        foreach (var dir in directions)
        {
            for (int i = 1; i <= 3; i++)
            {
                string key = $"pacman-{dir}-{i}";
                var bitmap = LoadBitmapAsset($"Assets/Sprites/pacman-{dir}/{i}.png");
                if (bitmap != null)
                {
                    loadedSprites[key] = bitmap;
                    Console.WriteLine($"[SpriteLoader] Loaded {key}");
                }
                else
                {
                    Console.WriteLine($"[SpriteLoader] Failed to load {key}");
                }
            }
        }

        // Load ghost sprites
        string[] ghosts = ["blinky", "pinky", "inky", "clyde"];
        foreach (var ghost in ghosts)
        {
            var bitmap = LoadBitmapAsset($"Assets/Sprites/ghosts/{ghost}.png");
            if (bitmap != null)
            {
                loadedSprites[ghost] = bitmap;
                Console.WriteLine($"[SpriteLoader] Loaded ghost sprite: {ghost}");
            }
            else
            {
                Console.WriteLine($"[SpriteLoader] Failed to load ghost sprite: {ghost}");
            }
        }

        // Load dot and fruit sprites
        string[] items = ["dot", "strawberry", "apple"];
        foreach (var item in items)
        {
            var bitmap = LoadBitmapAsset($"Assets/Sprites/other/{item}.png");
            if (bitmap != null)
            {
                loadedSprites[item] = bitmap;
                Console.WriteLine($"[SpriteLoader] Loaded item sprite: {item}");
            }
            else
            {
                Console.WriteLine($"[SpriteLoader] Failed to load item sprite: {item}");
            }
        }

        // Marshal loaded sprites back to the UI thread
        Dispatcher.UIThread.Post(() =>
        {
            foreach (var kvp in loadedSprites)
            {
                _sprites[kvp.Key] = kvp.Value;
            }
            Console.WriteLine($"[SpriteLoader] Successfully loaded {loadedSprites.Count} sprites on background thread");
        });
    }

    private void OnLoaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        Focus();
    }

    private void OnUnloaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _renderTimer.Stop();
        _viewModel?.Cleanup();
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_viewModel != null)
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
            _viewModel.DotEaten -= OnDotEaten;
            _viewModel.LivesChanged -= OnLivesChanged;
            _viewModel.GameStatusChanged -= OnGameStatusChanged;
        }

        _viewModel = DataContext as GameViewModel;

        if (_viewModel != null)
        {
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
            _viewModel.DotEaten += OnDotEaten;
            _viewModel.LivesChanged += OnLivesChanged;
            _viewModel.GameStatusChanged += OnGameStatusChanged;

            // Wait for sprites to be loaded before initializing canvas
            _ = Task.Run(async () =>
            {
                await WaitForSpritesAsync();
                Dispatcher.UIThread.Post(() =>
                {
                    InitializeGameCanvas();
                    InitializeScoreInputDialog();
                    ConnectScoreInputDialog();
                    _renderTimer.Start();
                });
            });
        }
    }

    /// <summary>
    /// Initializes the score input dialog from the UI tree.
    /// </summary>
    private void InitializeScoreInputDialog()
    {
        _scoreInputDialog = this.FindControl<ScoreInputDialog>("ScoreInputDialog");
        if (_scoreInputDialog != null)
        {
            Console.WriteLine("[GameView] Score input dialog initialized");
        }
    }

    /// <summary>
    /// Connects the score input dialog events to the ViewModel methods.
    /// </summary>
    private void ConnectScoreInputDialog()
    {
        // Dialog is connected through data binding and events
        Console.WriteLine("[GameView] Score input dialog connected");
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GameViewModel.GameStatus))
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (_viewModel?.GameStatus == GameStatus.Playing)
                {
                    RefreshMapShapes();
                }
            });
        }

        if (e.PropertyName == nameof(GameViewModel.ShowScoreInputDialog))
        {
            if (_viewModel?.ShowScoreInputDialog == true && _scoreInputDialog is not null)
            {
                Console.WriteLine("[GameView] Showing score input dialog");
                _scoreInputDialog.SetScore(_viewModel.Score);
                _scoreInputDialog.IsVisible = true;
                _scoreInputDialog.FocusInput();
            }
        }
    }

    private void InitializeGameCanvas()
    {
        if (_viewModel == null) return;

        GameCanvas.Children.Clear();
        _wallShapes.Clear();
        _dotShapes.Clear();
        _ghostImages.Clear();

        DrawStaticMap();
        CreateDynamicEntities();
    }

    private void DrawStaticMap()
    {
        if (_viewModel == null) return;

        var map = _viewModel.Map;
        int cellSize = GameConstants.CellSize;

        for (int row = 0; row < map.Height; row++)
        {
            for (int col = 0; col < map.Width; col++)
            {
                var cell = map.GetCell(row, col);
                double x = col * cellSize;
                double y = row * cellSize;

                switch (cell)
                {
                    case CellType.Wall:
                        var wall = new Rectangle
                        {
                            Width = cellSize,
                            Height = cellSize,
                            Fill = new SolidColorBrush(Color.FromRgb(33, 33, 222))
                        };
                        Canvas.SetLeft(wall, x);
                        Canvas.SetTop(wall, y);
                        GameCanvas.Children.Add(wall);
                        _wallShapes[(row, col)] = wall;
                        break;

                    case CellType.SmallDot:
                        Control dotControl;
                        if (_sprites.TryGetValue("dot", out var dotBitmap))
                        {
                            var dotImg = new Image
                            {
                                Source = dotBitmap,
                                Width = 8,
                                Height = 8
                            };
                            Canvas.SetLeft(dotImg, x + cellSize / 2 - 4);
                            Canvas.SetTop(dotImg, y + cellSize / 2 - 4);
                            dotControl = dotImg;
                        }
                        else
                        {
                            var smallDot = new Ellipse
                            {
                                Width = 4,
                                Height = 4,
                                Fill = Brushes.White
                            };
                            Canvas.SetLeft(smallDot, x + cellSize / 2 - 2);
                            Canvas.SetTop(smallDot, y + cellSize / 2 - 2);
                            dotControl = smallDot;
                        }
                        GameCanvas.Children.Add(dotControl);
                        _dotShapes[(row, col)] = dotControl;
                        break;

                    case CellType.BigDot:
                        Control bigDotControl;
                        if (_sprites.TryGetValue("dot", out var bigDotBitmap))
                        {
                            var bigDotImg = new Image
                            {
                                Source = bigDotBitmap,
                                Width = 14,
                                Height = 14
                            };
                            Canvas.SetLeft(bigDotImg, x + cellSize / 2 - 7);
                            Canvas.SetTop(bigDotImg, y + cellSize / 2 - 7);
                            bigDotControl = bigDotImg;
                        }
                        else
                        {
                            var bigDot = new Ellipse
                            {
                                Width = 12,
                                Height = 12,
                                Fill = Brushes.White
                            };
                            Canvas.SetLeft(bigDot, x + cellSize / 2 - 6);
                            Canvas.SetTop(bigDot, y + cellSize / 2 - 6);
                            bigDotControl = bigDot;
                        }
                        GameCanvas.Children.Add(bigDotControl);
                        _dotShapes[(row, col)] = bigDotControl;
                        break;

                    case CellType.Cherry:
                        if (_sprites.TryGetValue("strawberry", out var cherryBitmap))
                        {
                            _cherryImage = new Image
                            {
                                Source = cherryBitmap,
                                Width = 16,
                                Height = 16
                            };
                            Canvas.SetLeft(_cherryImage, x + cellSize / 2 - 8);
                            Canvas.SetTop(_cherryImage, y + cellSize / 2 - 8);
                            GameCanvas.Children.Add(_cherryImage);
                        }
                        else
                        {
                            var cherry = new Ellipse
                            {
                                Width = 14,
                                Height = 14,
                                Fill = Brushes.Red
                            };
                            Canvas.SetLeft(cherry, x + cellSize / 2 - 7);
                            Canvas.SetTop(cherry, y + cellSize / 2 - 7);
                            GameCanvas.Children.Add(cherry);
                        }
                        break;

                    case CellType.GhostHouse:
                        var door = new Rectangle
                        {
                            Width = cellSize,
                            Height = 3,
                            Fill = Brushes.Pink
                        };
                        Canvas.SetLeft(door, x);
                        Canvas.SetTop(door, y);
                        GameCanvas.Children.Add(door);
                        break;
                }
            }
        }
    }

    private void CreateDynamicEntities()
    {
        if (_viewModel == null) return;

        int cellSize = GameConstants.CellSize;

        // Create Pac-Man with sprite
        _pacmanImage = new Image
        {
            Width = cellSize,
            Height = cellSize
        };
        UpdatePacmanSprite(Direction.Right);
        GameCanvas.Children.Add(_pacmanImage);

        Console.WriteLine($"[CreateDynamicEntities] Pac-Man created. Sprite loaded: {_pacmanImage.Source != null}");

        // Create ghost images with sprites
        string[] ghostNames = ["blinky", "pinky", "inky", "clyde"];
        for (int i = 0; i < _viewModel.Ghosts.Count; i++)
        {
            var ghost = _viewModel.Ghosts[i];

            // Create image for the ghost
            var ghostImage = new Image
            {
                Width = cellSize,
                Height = cellSize
            };

            string ghostName = i < ghostNames.Length ? ghostNames[i] : "blinky";
            bool spriteLoaded = false;

            if (_sprites.TryGetValue(ghostName, out var ghostBitmap))
            {
                ghostImage.Source = ghostBitmap;
                spriteLoaded = true;
            }
            else
            {
                // Fallback: use a colored rectangle if sprite is not loaded
                var ghostRect = new Rectangle
                {
                    Width = cellSize,
                    Height = cellSize,
                    Fill = ghost.Color
                };
                Canvas.SetLeft(ghostRect, ghost.X);
                Canvas.SetTop(ghostRect, ghost.Y);
                GameCanvas.Children.Add(ghostRect);
                _ghostImages.Add(ghostRect);
                Console.WriteLine($"[CreateDynamicEntities] Ghost {i} ({ghost.Name}) - No sprite, using fallback rectangle");
                continue;
            }

            GameCanvas.Children.Add(ghostImage);
            _ghostImages.Add(ghostImage);

            Console.WriteLine($"[CreateDynamicEntities] Ghost {i} ({ghost.Name}) created. Sprite loaded: {spriteLoaded}");
        }
    }

    private void UpdatePacmanSprite(Direction direction)
    {
        if (_pacmanImage == null) return;

        if (direction != Direction.None)
            _lastPacmanDirection = direction;

        string dirStr = _lastPacmanDirection switch
        {
            Direction.Up => "up",
            Direction.Down => "down",
            Direction.Left => "left",
            Direction.Right => "right",
            _ => "right"
        };

        int frame = _pacmanAnimFrame + 1;
        string key = $"pacman-{dirStr}-{frame}";

        if (_sprites.TryGetValue(key, out var sprite))
        {
            _pacmanImage.Source = sprite;
        }
    }

    private void RenderGame(object? sender, EventArgs e)
    {
        if (_viewModel == null) return;

        UpdateEntityPositions();
        UpdateDotVisibility();
        UpdateCherryVisibility();
        UpdateAnimation();
    }

    private void UpdateCherryVisibility()
    {
        if (_viewModel == null) return;
        var cherryPos = _viewModel.Map.GetCherryPosition();
        if (cherryPos.HasValue)
        {
            // If cherry image does not exist, create it
            if (_cherryImage == null)
            {
                if (_sprites.TryGetValue("strawberry", out var cherryBitmap))
                {
                    _cherryImage = new Image
                    {
                        Source = cherryBitmap,
                        Width = 16,
                        Height = 16
                    };
                    GameCanvas.Children.Add(_cherryImage);
                }
            }
            if (_cherryImage != null)
            {
                int cellSize = GameConstants.CellSize;
                Canvas.SetLeft(_cherryImage, cherryPos.Value.col * cellSize + cellSize / 2 - 8);
                Canvas.SetTop(_cherryImage, cherryPos.Value.row * cellSize + cellSize / 2 - 8);
                _cherryImage.IsVisible = true;
            }
        }
        else
        {
            if (_cherryImage != null)
            {
                _cherryImage.IsVisible = false;
            }
        }
    }

    private void UpdateAnimation()
    {
        _animCounter++;
        if (_animCounter >= AnimFrameDelay)
        {
            _animCounter = 0;
            _pacmanAnimFrame = (_pacmanAnimFrame + 1) % 3;

            if (_viewModel?.PacMan.CurrentDirection != Direction.None)
            {
                UpdatePacmanSprite(_viewModel!.PacMan.CurrentDirection);
            }
        }
    }

    private void UpdateEntityPositions()
    {
        if (_viewModel == null || _pacmanImage == null) return;

        // Update Pac-Man position
        Canvas.SetLeft(_pacmanImage, _viewModel.PacMan.X);
        Canvas.SetTop(_pacmanImage, _viewModel.PacMan.Y);

        // Update Pac-Man sprite based on direction
        if (_viewModel.PacMan.CurrentDirection != Direction.None)
        {
            UpdatePacmanSprite(_viewModel.PacMan.CurrentDirection);
        }

        // Update ghost positions
        for (int i = 0; i < _ghostImages.Count && i < _viewModel.Ghosts.Count; i++)
        {
            var ghostControl = _ghostImages[i];
            var ghost = _viewModel.Ghosts[i];

            Canvas.SetLeft(ghostControl, ghost.X);
            Canvas.SetTop(ghostControl, ghost.Y);
        }
    }

    private void UpdateDotVisibility()
    {
        if (_viewModel == null) return;

        var map = _viewModel.Map;
        var keysToRemove = new List<(int row, int col)>();

        foreach (var kvp in _dotShapes)
        {
            var cell = map.GetCell(kvp.Key.row, kvp.Key.col);
            if (cell == CellType.Empty)
            {
                GameCanvas.Children.Remove(kvp.Value);
                keysToRemove.Add(kvp.Key);
            }
        }

        foreach (var key in keysToRemove)
        {
            _dotShapes.Remove(key);
        }
    }

    private void RefreshMapShapes()
    {
        InitializeGameCanvas();
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (_viewModel == null) return;

        Direction direction = e.Key switch
        {
            Key.Up or Key.W => Direction.Up,
            Key.Down or Key.S => Direction.Down,
            Key.Left or Key.A => Direction.Left,
            Key.Right or Key.D => Direction.Right,
            _ => Direction.None
        };

        if (direction != Direction.None)
        {
            _viewModel.HandleKeyDown(direction);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            _viewModel.GoToMenuCommand.Execute(null);
            e.Handled = true;
        }
    }

    // Custom event handlers
    private void OnDotEaten(object? sender, int dotScore)
    {
        Console.WriteLine($"[DotEaten] Pac-Man ate a dot worth {dotScore} points");
    }

    private void OnLivesChanged(object? sender, int remainingLives)
    {
        Console.WriteLine($"[LivesChanged] Lives remaining: {remainingLives}");
    }

    private void OnGameStatusChanged(object? sender, GameStatus newStatus)
    {
        Console.WriteLine($"[GameStatusChanged] Status changed to: {newStatus}");
    }
}

/// <summary>
/// Converter to create a collection for lives display.
/// </summary>
public class LivesConverter : IValueConverter
{
    public static readonly LivesConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is int lives)
        {
            return Enumerable.Range(0, Math.Max(0, lives)).ToList();
        }
        return new List<int>();
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converter to show/hide game over overlay.
/// </summary>
public class GameOverConverter : IValueConverter
{
    public static readonly GameOverConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is GameStatus status)
        {
            return status == GameStatus.GameOver || status == GameStatus.Won;
        }
        return false;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
