using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CapstoneAvaloniaPacMan.Services;

namespace CapstoneAvaloniaPacMan.ViewModels;

/// <summary>
/// Main ViewModel that manages navigation between screens.
/// </summary>
public partial class MainWindowViewModel : ViewModelBase
{
    private readonly SoundService _soundService;
    private readonly ScoreService _scoreService;

    [ObservableProperty]
    private ViewModelBase _currentView;

    public MainWindowViewModel()
    {
        _soundService = new SoundService();
        _scoreService = new ScoreService();
        _currentView = CreateMenuViewModel();
    }

    private void NavigateTo(string viewName)
    {
        CurrentView = viewName switch
        {
            "Menu" => CreateMenuViewModel(),
            //"Game" => CreateGameViewModel(),
            "ScoreBoard" => CreateScoreBoardViewModel(),
            _ => CreateMenuViewModel()
        };
    }

    private MenuViewModel CreateMenuViewModel() =>
        new(_soundService, (Action<string>)NavigateTo);

    //private GameViewModel CreateGameViewModel() =>
        //new(_soundService, _scoreService, (Action<string>)NavigateTo);

    private ScoreBoardViewModel CreateScoreBoardViewModel() =>
        new(_scoreService, (Action<string>)NavigateTo);
}
