using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitSynchron.App.Models;
using GitSynchron.Core.Abstractions.GitHub;
using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Models.GitHub;

namespace GitSynchron.App.ViewModels;

/// <summary>
/// Логика экрана удаления: удаляет репозитории по одному, показывает прогресс,
/// умеет останавливаться и в конце даёт отчёт.
/// </summary>
public partial class DeleteViewModel : ViewModelBase
{
    private readonly IGitHubService _gitHub;
    private readonly string _token;
    private readonly IReadOnlyList<Repo> _repos;

    // Через него кнопка «Остановить» сообщает циклу удаления, что пора остановиться.
    private CancellationTokenSource? _cancellation;

    /// <summary>Какой репозиторий удаляется сейчас.</summary>
    [ObservableProperty]
    private string? _currentRepoName;

    /// <summary>Сколько репозиториев уже обработано.</summary>
    [ObservableProperty]
    private int _processedCount;

    /// <summary>Прогресс в процентах (0–100) для ProgressBar.</summary>
    [ObservableProperty]
    private double _progressPercent;

    /// <summary>Удаление идёт прямо сейчас.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StopCommand))]
    [NotifyCanExecuteChangedFor(nameof(BackCommand))]
    private bool _isRunning;

    /// <summary>Удаление закончено (полностью или остановлено).</summary>
    [ObservableProperty]
    private bool _isFinished;

    /// <summary>Сколько удалено.</summary>
    [ObservableProperty]
    private int _deletedCount;

    /// <summary>Сколько не удалось удалить.</summary>
    [ObservableProperty]
    private int _failedCount;

    /// <summary>Сколько пропущено из-за остановки.</summary>
    [ObservableProperty]
    private int _skippedCount;

    /// <summary>Итоговая строка отчёта.</summary>
    [ObservableProperty]
    private string _summary = string.Empty;

    /// <summary>Создаёт view-модель удаления.</summary>
    /// <param name="gitHub">Сервис GitHub.</param>
    /// <param name="token">Токен пользователя.</param>
    /// <param name="repos">Репозитории для удаления.</param>
    public DeleteViewModel(IGitHubService gitHub, string token, IReadOnlyList<Repo> repos)
    {
        _gitHub = gitHub;
        _token = token;
        _repos = repos;
        TotalCount = repos.Count;
    }

    /// <summary>Пользователь нажал «Назад к списку» после окончания.</summary>
    public event Action? BackRequested;

    /// <summary>Сколько репозиториев нужно удалить.</summary>
    public int TotalCount { get; }

    /// <summary>Итоговый отчёт: по строке на каждый репозиторий.</summary>
    public ObservableCollection<DeletionResult> Results { get; } = new();

    /// <summary>Команда запуска удаления. Репозитории удаляются строго по одному.</summary>
    [RelayCommand]
    private async Task StartAsync()
    {
        if (IsRunning || IsFinished)
        {
            return;
        }

        _cancellation = new CancellationTokenSource();
        IsRunning = true;

        try
        {
            foreach (Repo repo in _repos)
            {
                if (_cancellation.IsCancellationRequested)
                {
                    AddResult(repo, DeletionStatus.Skipped, "Удаление остановлено пользователем.");
                    continue;
                }

                CurrentRepoName = repo.FullName;

                try
                {
                    await _gitHub.DeleteRepositoryAsync(_token, repo.Owner, repo.Name, _cancellation.Token);
                    AddResult(repo, DeletionStatus.Deleted, null);
                }
                catch (OperationCanceledException)
                {
                    AddResult(repo, DeletionStatus.Skipped,
                        "Остановлено во время запроса — проверьте этот репозиторий на GitHub.");
                }
                catch (GitHubApiException ex)
                {
                    AddResult(repo, DeletionStatus.Failed, ex.Message);
                }
            }
        }
        finally
        {
            CurrentRepoName = null;
            IsRunning = false;
            IsFinished = true;
            Summary = $"Удалено: {DeletedCount}, с ошибкой: {FailedCount}, пропущено: {SkippedCount}.";

            _cancellation.Dispose();
            _cancellation = null;
        }
    }

    /// <summary>Команда «Остановить»: текущий репозиторий дообрабатывается, остальные пропускаются.</summary>
    [RelayCommand(CanExecute = nameof(CanStop))]
    private void Stop()
    {
        _cancellation?.Cancel();
    }

    /// <summary>Остановить можно только во время удаления.</summary>
    private bool CanStop()
    {
        return IsRunning;
    }

    /// <summary>Команда «Назад к списку».</summary>
    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void Back()
    {
        BackRequested?.Invoke();
    }

    /// <summary>Вернуться можно, только когда удаление не идёт.</summary>
    private bool CanGoBack()
    {
        return !IsRunning;
    }

    /// <summary>Добавляет строку в отчёт и обновляет счётчики и прогресс.</summary>
    private void AddResult(Repo repo, DeletionStatus status, string? error)
    {
        Results.Add(new DeletionResult(repo.FullName, status, error));

        if (status == DeletionStatus.Deleted)
        {
            DeletedCount++;
        }
        else if (status == DeletionStatus.Failed)
        {
            FailedCount++;
        }
        else
        {
            SkippedCount++;
        }

        ProcessedCount = Results.Count;
        ProgressPercent = ProcessedCount * 100.0 / TotalCount;
    }
}
