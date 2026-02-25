using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CapstoneAvaloniaPacMan.Models;

namespace CapstoneAvaloniaPacMan.Services;

/// <summary>
/// Service for saving and loading scores from JSON file.
/// Uses async StreamReader/StreamWriter with specific exception handling.
/// </summary>
public class ScoreService
{
    private const string ScoreFileName = "scores.json";
    private readonly string _scorePath;

    public ScoreService()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string appFolder = Path.Combine(appData, "CapstoneAvaloniaPacMan");
        Directory.CreateDirectory(appFolder);
        _scorePath = Path.Combine(appFolder, ScoreFileName);
    }

    /// <summary>
    /// Loads scores from JSON file asynchronously using StreamReader.
    /// </summary>
    public async Task<List<ScoreEntry>> LoadScoresAsync()
    {
        try
        {
            if (File.Exists(_scorePath))
            {
                using var reader = new StreamReader(_scorePath);
                string json = await reader.ReadToEndAsync();
                return JsonSerializer.Deserialize<List<ScoreEntry>>(json) ?? GetDefaultScores();
            }
        }
        catch (FileNotFoundException ex)
        {
            Console.WriteLine($"[ScoreService] Score file not found: {ex.Message}");
        }
        catch (IOException ex)
        {
            Console.WriteLine($"[ScoreService] I/O error reading scores: {ex.Message}");
        }
        catch (JsonException ex)
        {
            Console.WriteLine($"[ScoreService] Error parsing score JSON: {ex.Message}");
        }

        return GetDefaultScores();
    }

    /// <summary>
    /// Synchronous wrapper for LoadScoresAsync for backward compatibility.
    /// </summary>
    public List<ScoreEntry> LoadScores()
    {
        return LoadScoresAsync().GetAwaiter().GetResult();
    }

    /// <summary>
    /// Saves scores to JSON file asynchronously using StreamWriter.
    /// </summary>
    public async Task SaveScoresAsync(List<ScoreEntry> scores)
    {
        try
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(scores, options);
            using var writer = new StreamWriter(_scorePath, false);
            await writer.WriteAsync(json);
        }
        catch (IOException ex)
        {
            Console.WriteLine($"[ScoreService] I/O error saving scores: {ex.Message}");
        }
        catch (JsonException ex)
        {
            Console.WriteLine($"[ScoreService] Error serializing scores: {ex.Message}");
        }
    }

    /// <summary>
    /// Synchronous wrapper for SaveScoresAsync for backward compatibility.
    /// </summary>
    public void SaveScores(List<ScoreEntry> scores)
    {
        SaveScoresAsync(scores).GetAwaiter().GetResult();
    }

    public void AddScore(ScoreEntry entry)
    {
        var scores = LoadScores();
        scores.Add(entry);
        scores = scores.OrderByDescending(s => s.Score).Take(10).ToList();
        SaveScores(scores);
    }

    private static List<ScoreEntry> GetDefaultScores() =>
     [
         new ScoreEntry("IM", 10000),
        new ScoreEntry("SO", 8500),
        new ScoreEntry("TI", 7000),
        new ScoreEntry("RED", 5500),
        new ScoreEntry("MEGH", 3000)
     ];

}
