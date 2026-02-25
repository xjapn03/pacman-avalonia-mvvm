using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using CapstoneAvaloniaPacMan.ViewModels;

namespace CapstoneAvaloniaPacMan.Views;

public partial class ScoreInputDialog : UserControl
{
    private GameViewModel? _viewModel;

    public ScoreInputDialog()
    {
        this.InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        _viewModel = DataContext as GameViewModel;
    }

    public void SetScore(int score)
    {
        var scoreText = this.FindControl<TextBlock>("ScoreText");
        if (scoreText is not null)
        {
            scoreText.Text = $"Score: {score}";
        }
    }

    private void OnSubmitClicked(object? sender, RoutedEventArgs e)
    {
        var nameInput = this.FindControl<TextBox>("NameInput");
        var name = nameInput?.Text ?? "Player";
        if (string.IsNullOrWhiteSpace(name))
            name = "Player";

        Console.WriteLine($"[ScoreInputDialog] Submitting score with name: {name}");

        if (_viewModel is not null)
        {
            _viewModel.OnScoreNameSubmitted(name);
        }
    }

    private void OnSkipClicked(object? sender, RoutedEventArgs e)
    {
        Console.WriteLine("[ScoreInputDialog] User skipped score submission");

        if (_viewModel is not null)
        {
            _viewModel.OnScoreNameSubmitted("PLAYER");
        }
    }

    public void FocusInput()
    {
        var nameInput = this.FindControl<TextBox>("NameInput");
        nameInput?.Focus();
    }
}
