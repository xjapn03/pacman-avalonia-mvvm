using System;
using System.Collections.Generic;

namespace CapstoneAvaloniaPacMan.Models;

/// <summary>
/// Subject class for the Observer pattern.
/// Maintains a list of observers and notifies them of game events.
/// </summary>
public class GameEventNotifier
{
    private readonly List<IGameEventObserver> _observers = [];

    /// <summary>
    /// Subscribes an observer to receive game event notifications.
    /// </summary>
    public void Subscribe(IGameEventObserver observer)
    {
        if (!_observers.Contains(observer))
        {
            _observers.Add(observer);
            Console.WriteLine($"[GameEventNotifier] Observer subscribed: {observer.GetType().Name}");
        }
    }

    /// <summary>
    /// Unsubscribes an observer from game event notifications.
    /// </summary>
    public void Unsubscribe(IGameEventObserver observer)
    {
        _observers.Remove(observer);
        Console.WriteLine($"[GameEventNotifier] Observer unsubscribed: {observer.GetType().Name}");
    }

    /// <summary>
    /// Notifies all observers that the score has changed.
    /// </summary>
    public void NotifyScoreChanged(int newScore)
    {
        foreach (var observer in _observers)
        {
            observer.OnScoreChanged(newScore);
        }
    }

    /// <summary>
    /// Notifies all observers that a life was lost.
    /// </summary>
    public void NotifyLifeLost(int remainingLives)
    {
        foreach (var observer in _observers)
        {
            observer.OnLifeLost(remainingLives);
        }
    }

    /// <summary>
    /// Notifies all observers that the game is over.
    /// </summary>
    public void NotifyGameOver(int finalScore)
    {
        foreach (var observer in _observers)
        {
            observer.OnGameOver(finalScore);
        }
    }

    /// <summary>
    /// Notifies all observers that the player won.
    /// </summary>
    public void NotifyGameWon(int finalScore)
    {
        foreach (var observer in _observers)
        {
            observer.OnGameWon(finalScore);
        }
    }
}
