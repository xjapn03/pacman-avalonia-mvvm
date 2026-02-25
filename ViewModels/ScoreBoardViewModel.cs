using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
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

        // Load scores asynchronously without blocking UI
        _ = Task.Run(async () =>
        {
            try
            {
                var scores = await scoreService.LoadScoresAsync();
                var topScores = scores.OrderByDescending(s => s.Score).Take(10).ToList();

                foreach (var score in topScores)
                {
                    Scores.Add(score);
                }

                Console.WriteLine($"[ScoreBoardViewModel] Loaded {Scores.Count} scores");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ScoreBoardViewModel] Error loading scores: {ex.Message}");
            }
        });
    }

    [RelayCommand]
    private void GoBack()
    {
        _navigateAction("Menu");
    }
}
