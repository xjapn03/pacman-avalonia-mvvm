using System;
using System.Text.Json.Serialization;

namespace CapstoneAvaloniaPacMan.Models;

/// <summary>
/// Score entry for the scoreboard.
/// </summary>
public class ScoreEntry
{
    [JsonPropertyName("name")]
    public string PlayerName { get; set; } = "CurrentPlayer";

    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonIgnore]
    public DateTime Date { get; set; } = DateTime.Now;

    public ScoreEntry() { }

    public ScoreEntry(string playerName, int score)
    {
        PlayerName = playerName;
        Score = score;
        Date = DateTime.Now;
    }
}

