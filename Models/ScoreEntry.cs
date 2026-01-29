using System;

namespace CapstoneAvaloniaPacMan.Models;

/// <summary>
/// Score entry for the scoreboard.
/// </summary>
public class ScoreEntry
{
    public string PlayerName { get; set; } = "CurrentPlayer";
    public int Score { get; set; }
    public DateTime Date { get; set; } = DateTime.Now;

    public ScoreEntry() { }

    public ScoreEntry(string playerName, int score)
    {
        PlayerName = playerName;
        Score = score;
        Date = DateTime.Now;
    }
}
