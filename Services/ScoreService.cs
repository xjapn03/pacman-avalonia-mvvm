using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using CapstoneAvaloniaPacMan.Models;

namespace CapstoneAvaloniaPacMan.Services;

/// <summary>
/// Service for saving and loading scores from JSON file.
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
    /// Loads scores from JSON file using StreamReader.
    /// </summary>
    public List<ScoreEntry> LoadScores()
    {
        try
        {
            if (File.Exists(_scorePath))
            {
                using var reader = new StreamReader(_scorePath);
                string json = reader.ReadToEnd();
                return JsonSerializer.Deserialize<List<ScoreEntry>>(json) ?? GetDefaultScores();
            }
        }
        catch { }

        return GetDefaultScores();
    }

    /// <summary>
    /// Saves scores to JSON file using StreamWriter.
    /// </summary>
    public void SaveScores(List<ScoreEntry> scores)
    {
        try
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(scores, options);
            using var writer = new StreamWriter(_scorePath, false);
            writer.Write(json);
        }
        catch { }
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
