using System;
using System.IO;
using System.Threading.Tasks;
using NetCoreAudio;

namespace CapstoneAvaloniaPacMan.Services;

/// <summary>
/// Sound service for game audio effects using real .wav files.
/// Uses NetCoreAudio for cross-platform audio playback (Windows, Linux, macOS).
/// </summary>
public class SoundService
{
    private bool _isMuted;
    private readonly string _soundsPath;
    
    private readonly Player _eatDotPlayer;
    private readonly Player _eatFruitPlayer;
    private readonly Player _eatGhostPlayer;
    private readonly Player _deathPlayer;
    private readonly Player _startPlayer;

    public bool IsMuted
    {
        get => _isMuted;
        set => _isMuted = value;
    }

    public SoundService()
    {
        _soundsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Sprites", "sounds");
        
        _eatDotPlayer = new Player();
        _eatFruitPlayer = new Player();
        _eatGhostPlayer = new Player();
        _deathPlayer = new Player();
        _startPlayer = new Player();
    }

    public void ToggleMute() => _isMuted = !_isMuted;

    /// <summary>
    /// Plays a sound file asynchronously on a background thread using Task.Run.
    /// </summary>
    private async Task PlaySoundAsync(Player player, string fileName)
    {
        if (_isMuted) return;
        
        try
        {
            var filePath = Path.Combine(_soundsPath, fileName);
            if (File.Exists(filePath))
            {
                await player.Play(filePath);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SoundService] Error playing {fileName}: {ex.Message}");
        }
    }

    public void PlayEatDot()
    {
        if (_isMuted) return;
        Task.Run(async () => await PlaySoundAsync(_eatDotPlayer, "eat_dot_0.wav"));
    }

    public void PlayEatBigDot()
    {
        if (_isMuted) return;
        Task.Run(async () => await PlaySoundAsync(_eatFruitPlayer, "eat_fruit.wav"));
    }

    public void PlayEatGhost()
    {
        if (_isMuted) return;
        Task.Run(async () => await PlaySoundAsync(_eatGhostPlayer, "eat_ghost.wav"));
    }

    public void PlayDeath()
    {
        if (_isMuted) return;
        Task.Run(async () => await PlaySoundAsync(_deathPlayer, "death_0.wav"));
    }

    public void PlayGameOver()
    {
        if (_isMuted) return;
        Task.Run(async () => await PlaySoundAsync(_deathPlayer, "death_0.wav"));
    }

    public void PlayStart()
    {
        if (_isMuted) return;
        Task.Run(async () => await PlaySoundAsync(_startPlayer, "start.wav"));
    }

    public void PlayEatCherry()
    {
        if (_isMuted) return;
        Task.Run(async () => await PlaySoundAsync(_eatFruitPlayer, "eat_fruit.wav"));
    }
}
