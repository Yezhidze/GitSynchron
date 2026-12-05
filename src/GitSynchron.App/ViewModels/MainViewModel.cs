using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitSynchron.Core.Abstractions.GitHub;
using GitSynchron.Core.Models.GitHub;
using Microsoft.Extensions.Logging;

namespace GitSynchron.App.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly IGitHubApiClient _api;
    private readonly ILogger<MainViewModel> _logger;

    [ObservableProperty]
    private string _owner = string.Empty;

    [ObservableProperty]
    private string _status = "Готово";

    [ObservableProperty]
    private bool _isBusy;

    public ObservableCollection<GitHubRepository> Repositories { get; } = new();

    public MainViewModel(IGitHubApiClient api, ILogger<MainViewModel> logger)
    {
        _api = api;
        _logger = logger;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (string.IsNullOrWhiteSpace(Owner))
        {
            Status = "Укажите владельца (например, dotnet).";
            return;
        }

        try
        {
            IsBusy = true;
            Status = "Загрузка репозиториев...";

            var repos = await _api.GetRepositoriesAsync(Owner.Trim());
            Repositories.Clear();
            foreach (var repo in repos)
            {
                Repositories.Add(repo);
            }

            Status = $"Загружено репозиториев: {Repositories.Count}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Не удалось загрузить репозитории для {Owner}", Owner);
            Status = $"Ошибка: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}