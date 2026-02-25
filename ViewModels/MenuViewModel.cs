using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CapstoneAvaloniaPacMan.Services;

namespace CapstoneAvaloniaPacMan.ViewModels;

/// <summary>
/// ViewModel for the main menu screen.
/// </summary>
public partial class MenuViewModel : ViewModelBase
{
    private readonly SoundService _soundService;
    private readonly Action<string> _navigateAction;


    [ObservableProperty]
    private bool _isMuted;

    public string MuteButtonText => IsMuted ? "UNMUTE" : "MUTE";

    public MenuViewModel(SoundService soundService, Action<string> navigateAction)
    {
        _soundService = soundService;
        _navigateAction = navigateAction;
        _isMuted = soundService.IsMuted;
    }

    [RelayCommand]
    private void StartGame()
    {
        _navigateAction("Game");
    }

    [RelayCommand]
    private void OpenScoreBoard()
    {
        _navigateAction("ScoreBoard");
    }

    [RelayCommand]
    private void ExitGame()
    {
        Environment.Exit(0);
    }

    [RelayCommand]
    private void ToggleMute()
    {
        _soundService.ToggleMute();
        IsMuted = _soundService.IsMuted;
        OnPropertyChanged(nameof(MuteButtonText));
    }
}
