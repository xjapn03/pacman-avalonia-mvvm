using System;
using System.Collections.Generic;
using System.Linq;

namespace CapstoneAvaloniaPacMan.Models;

/// <summary>
/// Static game map with classic Pac-Man layout.
/// Legend: # = Wall, . = Small Dot, O = Big Dot, - = Ghost House, C = Cherry, (space) = Empty
/// </summary>
public class GameMap
{
    private readonly CellType[,] _cells;
    private readonly CellType[,] _originalCells;

    public int Width => GameConstants.BoardWidth;
    public int Height => GameConstants.BoardHeight;

    // PacMan spawn position (center-bottom area)
    public (int row, int col) PacManSpawn => (23, 14);

    // Ghost spawn positions (center of ghost house)
    public (int row, int col)[] GhostSpawnsArray =>
    [
        (14, 11),
        (14, 14),
        (14, 16)
    ];
    public IEnumerable<(int row, int col)> GhostSpawns => GhostSpawnsArray;

    private static readonly string[] MapLayout =
    [
        "############################",  // 0
        "#............##............#",  // 1
        "#.####.#####.##.#####.####.#",  // 2
        "#O####.#####.##.#####.####O#",  // 3
        "#.####.#####.##.#####.####.#",  // 4
        "#..........................#",  // 5
        "#.####.##.########.##.####.#",  // 6
        "#.####.##.########.##.####.#",  // 7
        "#......##....##....##......#",  // 8
        "######.#####.##.#####.######",  // 9
        "     #.#####.##.#####.#     ",  // 10
        "     #.##..........##.#     ",  // 11
        "     #.##.###--###.##.#     ",  // 12 - ghost house door
        "######.##.#      #.##.######",  // 13
        "......    #      #    ......",  // 14 - tunnel row
        "######.##.#      #.##.######",  // 15
        "     #.##.########.##.#     ",  // 16
        "     #.##..........##.#     ",  // 17
        "     #.##.########.##.#     ",  // 18
        "######.##.########.##.######",  // 19
        "#............##............#",  // 20
        "#.####.#####.##.#####.####.#",  // 21
        "#.####.#####.##.#####.####.#",  // 22
        "#O..##........P.......##..O#",  // 23 - PacMan spawns at P (col 14)
        "###.##.##.########.##.##.###",  // 24
        "###.##.##.########.##.##.###",  // 25
        "#......##....##....##......#",  // 26
        "#.##########.##.##########.#",  // 27
        "#.##########.##.##########.#",  // 28
        "#..........................#",  // 29
        "############################"   // 30
    ];

    private (int row, int col)? _cherryPosition = null;
    private readonly Random _random = new();

    /// <summary>
    /// Returns true if a cherry is currently present on the map.
    /// </summary>
    public bool HasCherry => _cherryPosition.HasValue;

    /// <summary>
    /// Returns the current cherry position if present.
    /// </summary>
    public (int row, int col)? GetCherryPosition() => _cherryPosition;

    /// <summary>
    /// Places a cherry at a random valid position (empty or dot cell, not wall/ghost house).
    /// Returns true if placed, false if not possible.
    /// </summary>
    public bool PlaceCherryRandomly()
    {
        // Get all valid positions (not wall, not ghost house, not PacMan spawn, not ghost spawns, not already cherry)
        var validCells = new List<(int row, int col)>();
        for (int row = 0; row < Height; row++)
        {
            for (int col = 0; col < Width; col++)
            {
                var cell = _cells[row, col];
                if ((cell == CellType.Empty || cell == CellType.SmallDot || cell == CellType.BigDot)
                    && (row, col) != PacManSpawn
                    && !GhostSpawnsArray.Contains((row, col))
                    && cell != CellType.GhostHouse // Prevent cherry in ghost house
                    && _cherryPosition != (row, col))
                {
                    validCells.Add((row, col));
                }
            }
        }
        if (validCells.Count == 0)
            return false;
        var idx = _random.Next(validCells.Count);
        var pos = validCells[idx];
        // Save previous cell type if needed (optional: for restoring dot after cherry eaten)
        _cells[pos.row, pos.col] = CellType.Cherry;
        _cherryPosition = pos;
        return true;
    }

    /// <summary>
    /// Removes the cherry from the map (sets cell to empty).
    /// </summary>
    public void RemoveCherry()
    {
        if (_cherryPosition.HasValue)
        {
            var (row, col) = _cherryPosition.Value;
            // Remove cherry (set to empty)
            if (_cells[row, col] == CellType.Cherry)
                _cells[row, col] = CellType.Empty;
            _cherryPosition = null;
        }
    }

    public GameMap()
    {
        _cells = new CellType[Height, Width];
        _originalCells = new CellType[Height, Width];
        InitializeMap();
    }

    private void InitializeMap()
    {
        for (int row = 0; row < Height; row++)
        {
            string line = row < MapLayout.Length ? MapLayout[row] : new string('#', Width);
            for (int col = 0; col < Width; col++)
            {
                char c = col < line.Length ? line[col] : '#';
                _cells[row, col] = CharToCellType(c);
                _originalCells[row, col] = _cells[row, col];
            }
        }
    }

    private static CellType CharToCellType(char c) => c switch
    {
        '#' => CellType.Wall,
        '.' => CellType.SmallDot,
        'O' => CellType.BigDot,
        '-' => CellType.GhostHouse,
        'C' => CellType.Cherry,
        'P' => CellType.Empty,  // PacMan spawn marker
        _ => CellType.Empty
    };

    public CellType GetCell(int row, int col)
    {
        if (row < 0 || row >= Height || col < 0 || col >= Width)
            return CellType.Wall;
        return _cells[row, col];
    }

    public void SetCell(int row, int col, CellType type)
    {
        if (row >= 0 && row < Height && col >= 0 && col < Width)
            _cells[row, col] = type;
    }

    public bool IsWalkable(int row, int col)
    {
        var cell = GetCell(row, col);
        return cell != CellType.Wall && cell != CellType.GhostHouse;
    }

    public bool IsWalkableForGhost(int row, int col)
    {
        var cell = GetCell(row, col);
        return cell != CellType.Wall;
    }

    /// <summary>
    /// Checks if entity at position (x,y) can move in given direction.
    /// Uses center-based collision with tolerance for smooth cornering.
    /// </summary>
    public bool CanMove(double x, double y, Direction direction)
    {
        int cellSize = GameConstants.CellSize;

        // Calculate center of entity
        double centerX = x + cellSize / 2.0;
        double centerY = y + cellSize / 2.0;

        // Current grid position
        int currentRow = (int)(centerY / cellSize);
        int currentCol = (int)(centerX / cellSize);

        // Target cell based on direction
        int targetRow = currentRow;
        int targetCol = currentCol;

        switch (direction)
        {
            case Direction.Up: targetRow--; break;
            case Direction.Down: targetRow++; break;
            case Direction.Left: targetCol--; break;
            case Direction.Right: targetCol++; break;
            default: return false;
        }

        // Check if target cell is walkable
        if (!IsWalkable(targetRow, targetCol))
            return false;

        // For perpendicular movement, check alignment tolerance
        const double alignmentTolerance = 5.0;

        if (direction == Direction.Up || direction == Direction.Down)
        {
            // Must be roughly aligned horizontally
            double cellCenterX = currentCol * cellSize + cellSize / 2.0;
            return Math.Abs(centerX - cellCenterX) <= alignmentTolerance;
        }
        else
        {
            // Must be roughly aligned vertically
            double cellCenterY = currentRow * cellSize + cellSize / 2.0;
            return Math.Abs(centerY - cellCenterY) <= alignmentTolerance;
        }
    }

    /// <summary>
    /// Checks if movement to a specific position is valid (no wall collision).
    /// </summary>
    public bool CanMoveToPosition(double x, double y, Direction direction)
    {
        int cellSize = GameConstants.CellSize;
        const double hitboxMargin = 2.0;

        // Calculate hitbox corners based on movement direction
        double left = x + hitboxMargin;
        double right = x + cellSize - hitboxMargin;
        double top = y + hitboxMargin;
        double bottom = y + cellSize - hitboxMargin;

        // Check the cells that the hitbox overlaps
        int minCol = (int)(left / cellSize);
        int maxCol = (int)(right / cellSize);
        int minRow = (int)(top / cellSize);
        int maxRow = (int)(bottom / cellSize);

        for (int row = minRow; row <= maxRow; row++)
        {
            for (int col = minCol; col <= maxCol; col++)
            {
                if (!IsWalkable(row, col))
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Checks if ghost can move to position (ghosts can pass through ghost house).
    /// </summary>
    public bool CanMoveToPositionForGhost(double x, double y)
    {
        int cellSize = GameConstants.CellSize;
        const double hitboxMargin = 2.0;

        double left = x + hitboxMargin;
        double right = x + cellSize - hitboxMargin;
        double top = y + hitboxMargin;
        double bottom = y + cellSize - hitboxMargin;

        int minCol = (int)(left / cellSize);
        int maxCol = (int)(right / cellSize);
        int minRow = (int)(top / cellSize);
        int maxRow = (int)(bottom / cellSize);

        for (int row = minRow; row <= maxRow; row++)
        {
            for (int col = minCol; col <= maxCol; col++)
            {
                if (!IsWalkableForGhost(row, col))
                    return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Returns all cells as a flat sequence of (row, col, CellType) tuples using LINQ.
    /// </summary>
    public IEnumerable<(int row, int col, CellType type)> GetAllCells()
    {
        return Enumerable.Range(0, Height)
            .SelectMany(row => Enumerable.Range(0, Width)
                .Select(col => (row, col, type: _cells[row, col])));
    }

    /// <summary>
    /// Counts remaining dots on the map using LINQ.
    /// </summary>
    public int CountRemainingDots()
    {
        return GetAllCells()
            .Count(cell => cell.type == CellType.SmallDot || cell.type == CellType.BigDot);
    }

    /// <summary>
    /// Resets the map to original state.
    /// </summary>
    public void Reset()
    {
        for (int row = 0; row < Height; row++)
        {
            for (int col = 0; col < Width; col++)
            {
                _cells[row, col] = _originalCells[row, col];
            }
        }
        _cherryPosition = null;
    }
}
