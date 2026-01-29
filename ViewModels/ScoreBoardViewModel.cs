using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CapstoneAvaloniaPacMan.Models;
using CapstoneAvaloniaPacMan.Services;

namespace CapstoneAvaloniaPacMan.ViewModels;

/// <summary>
/// ViewModel for the score board screen.
/// </summary>
public partial class ScoreBoardViewModel : ViewModelBase
{
    private readonly Action<string> _navigateAction;

    public ObservableCollection<ScoreEntry> Scores { get; } = [];

    public ScoreBoardViewModel(ScoreService scoreService, Action<string> navigateAction)
    {
        _navigateAction = navigateAction;
        
        var scores = scoreService.LoadScores();
        foreach (var score in scores.OrderByDescending(s => s.Score).Take(10))
        {
            Scores.Add(score);
        }
    }

    [RelayCommand]
    private void GoBack()
    {
        _navigateAction("Menu");
    }
}
