using System;
using System.IO;
using CapstoneAvaloniaPacMan.Models;

namespace CapstoneAvaloniaPacMan.Services;

/// <summary>
/// Concrete observer that logs game events to a file using StreamWriter.
/// Implements IGameEventObserver as part of the Observer pattern.
/// </summary>
public class GameLogger : IGameEventObserver
{
    private readonly string _logPath;

    public GameLogger()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string appFolder = Path.Combine(appData, "CapstoneAvaloniaPacMan");
        Directory.CreateDirectory(appFolder);
        _logPath = Path.Combine(appFolder, "game_log.txt");
    }

    private void WriteLog(string message)
    {
        try
        {
            using var writer = new StreamWriter(_logPath, append: true);
            writer.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}");
        }
        catch (IOException ex)
        {
            Console.WriteLine($"[GameLogger] Failed to write log: {ex.Message}");
        }
    }

    public void OnScoreChanged(int newScore)
    {
        WriteLog($"Score changed to: {newScore}");
    }

    public void OnLifeLost(int remainingLives)
    {
        WriteLog($"Life lost. Remaining lives: {remainingLives}");
    }

    public void OnGameOver(int finalScore)
    {
        WriteLog($"GAME OVER. Final score: {finalScore}");
    }

    public void OnGameWon(int finalScore)
    {
        WriteLog($"GAME WON. Final score: {finalScore}");
    }
}
