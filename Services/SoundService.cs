using System;
using System.Threading.Tasks;

namespace CapstoneAvaloniaPacMan.Services;

/// <summary>
/// Simple sound service for game audio effects.
/// Uses NAudio-free approach with system sounds as fallback.
/// </summary>
public class SoundService
{
    private bool _isMuted;

    public bool IsMuted
    {
        get => _isMuted;
        set => _isMuted = value;
    }

    public void ToggleMute() => _isMuted = !_isMuted;

    public void PlayEatDot()
    {
        if (_isMuted) return;
        // Console beep as simple sound effect
        Task.Run(() =>
        {
            try { Console.Beep(1000, 50); } catch { }
        });
    }

    public void PlayEatBigDot()
    {
        if (_isMuted) return;
        Task.Run(() =>
        {
            try { Console.Beep(1500, 100); } catch { }
        });
    }

    public void PlayDeath()
    {
        if (_isMuted) return;
        Task.Run(() =>
        {
            try
            {
                Console.Beep(400, 100);
                Console.Beep(300, 100);
                Console.Beep(200, 200);
            }
            catch { }
        });
    }

    public void PlayGameOver()
    {
        if (_isMuted) return;
        Task.Run(() =>
        {
            try
            {
                Console.Beep(300, 200);
                Console.Beep(250, 200);
                Console.Beep(200, 400);
            }
            catch { }
        });
    }
}
