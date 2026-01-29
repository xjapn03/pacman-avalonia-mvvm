using System;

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
    public (int row, int col)[] GhostSpawns => 
    [
        (14, 11),
        (14, 14),
        (14, 16)
    ];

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

    
}
