namespace CapstoneAvaloniaPacMan.Models;

/// <summary>
/// Observer interface for game events.
/// Implements the Observer pattern to decouple game logic from its consumers.
/// </summary>
public interface IGameEventObserver
{
    /// <summary>
    /// Called when the score changes.
    /// </summary>
    void OnScoreChanged(int newScore);

    /// <summary>
    /// Called when a life is lost.
    /// </summary>
    void OnLifeLost(int remainingLives);

    /// <summary>
    /// Called when the game ends in defeat.
    /// </summary>
    void OnGameOver(int finalScore);

    /// <summary>
    /// Called when the player wins the game.
    /// </summary>
    void OnGameWon(int finalScore);
}
