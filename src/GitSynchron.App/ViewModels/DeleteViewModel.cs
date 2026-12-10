using System.Collections.ObjectModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitSynchron.App.Models;
using GitSynchron.App.Services;
using GitSynchron.Core.Abstractions.GitHub;
using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Models.GitHub;
using GitSynchron.Core.Models.Journal;
using GitSynchron.Core.Services;

namespace GitSynchron.App.ViewModels;

/// <summary>
/// Логика экрана удаления: удаляет репозитории по одному, показывает прогресс,
/// умеет останавливаться и в конце даёт отчёт.
/// Если пропал интернет, предлагает отложить удаление и ждёт, пока подключение вернётся.
/// Очередь ожидания хранится только в памяти: при закрытии программы она теряется.
/// </summary>
public partial class DeleteViewModel : ViewModelBase
{
    private readonly IGitHubService _gitHub;
    private readonly JournalService _journal;
    private readonly IFileDialogService _files;
    private readonly string _token;
    private readonly string _account;
    private readonly IReadOnlyList<Repo> _repos;

    // Как часто проверять, вернулся ли интернет, пока удаление отложено.
    private static readonly TimeSpan DefaultCheckInterval = TimeSpan.FromSeconds(10);

    private readonly TimeSpan _checkInterval;

    // Через него кнопка «Остановить» сообщает циклу удаления, что пора остановиться.
    private CancellationTokenSource? _cancellation;

    // Ответ пользователя на вопрос «Нет интернета: отложить или отменить?». true = отложить.
    private TaskCompletionSource<bool>? _deferAnswer;

    // Через него кнопка «Повторить сейчас» прерывает паузу между проверками сети.
    private CancellationTokenSource? _retryNow;

    // Почему оставшиеся репозитории пропущены. Меняется, если пользователь нажал «Отменить».
    private string _skipReason = "Удаление остановлено пользователем.";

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
    [NotifyCanExecuteChangedFor(nameof(SaveReportCommand))]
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

    /// <summary>Пропал интернет: показываем предупреждение и просим выбрать «Отложить» или «Отменить».</summary>
    [ObservableProperty]
    private bool _isConnectionLost;

    /// <summary>Удаление отложено: ждём, когда вернётся интернет.</summary>
    [ObservableProperty]
    private bool _isWaitingForConnection;

    /// <summary>Сколько репозиториев ещё не обработано (в очереди), включая текущий.</summary>
    [ObservableProperty]
    private int _pendingCount;

    /// <summary>Сообщение после «Сохранить отчёт»: куда сохранено или что пошло не так.</summary>
    [ObservableProperty]
    private string? _reportStatus;

    /// <summary>Итоговая строка отчёта.</summary>
    [ObservableProperty]
    private string _summary = string.Empty;

    /// <summary>Создаёт view-модель удаления.</summary>
    /// <param name="gitHub">Сервис GitHub.</param>
    /// <param name="journal">Журнал: каждое удаление записывается с номером операции.</param>
    /// <param name="files">Окно «Сохранить как…» для кнопки «Сохранить отчёт».</param>
    /// <param name="token">Токен пользователя.</param>
    /// <param name="account">Логин пользователя (попадёт в журнал).</param>
    /// <param name="repos">Репозитории для удаления.</param>
    /// <param name="checkInterval">Как часто проверять интернет при отложенном удалении (по умолчанию 10 секунд).</param>
    public DeleteViewModel(
        IGitHubService gitHub,
        JournalService journal,
        IFileDialogService files,
        string token,
        string account,
        IReadOnlyList<Repo> repos,
        TimeSpan? checkInterval = null)
    {
        _gitHub = gitHub;
        _journal = journal;
        _files = files;
        _token = token;
        _account = account;
        _repos = repos;
        _checkInterval = checkInterval ?? DefaultCheckInterval;
        TotalCount = repos.Count;
        PendingCount = repos.Count;
    }

    /// <summary>Пользователь нажал «Назад к списку» после окончания.</summary>
    public event Action? BackRequested;

    /// <summary>
    /// Номер этой операции удаления. Он записывается в журнал вместе с каждым репозиторием,
    /// и по нему потом собирается отчёт об операции.
    /// </summary>
    public Guid OperationId { get; } = Guid.NewGuid();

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
                    await RecordAsync(repo, DeletionStatus.Skipped, _skipReason);
                    continue;
                }

                CurrentRepoName = repo.FullName;
                await DeleteOneAsync(repo, _cancellation.Token);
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

    /// <summary>
    /// Удаляет один репозиторий. Если пропал интернет, не считает это ошибкой репозитория:
    /// спрашивает пользователя, ждёт подключения и пробует удалить этот же репозиторий снова.
    /// </summary>
    private async Task DeleteOneAsync(Repo repo, CancellationToken ct)
    {
        while (true)
        {
            try
            {
                await _gitHub.DeleteRepositoryAsync(_token, repo.Owner, repo.Name, ct);
                await RecordAsync(repo, DeletionStatus.Deleted, null);
                return;
            }
            catch (OperationCanceledException)
            {
                await RecordAsync(repo, DeletionStatus.Skipped,
                    "Остановлено во время запроса — проверьте этот репозиторий на GitHub.");
                return;
            }
            catch (GitHubApiException ex) when (ex.IsNetworkError)
            {
                // Интернета нет. Если подключение так и не вернулось, репозиторий не удалён, но и не «с ошибкой».
                bool connectionBack = await HandleConnectionLostAsync(ct);
                if (!connectionBack)
                {
                    await RecordAsync(repo, DeletionStatus.Skipped, "Не удалён: нет подключения к интернету.");
                    return;
                }

                // Интернет вернулся: цикл начнётся заново и снова попробует этот же репозиторий.
            }
            catch (GitHubApiException ex)
            {
                await RecordAsync(repo, DeletionStatus.Failed, ex.Message);
                return;
            }
        }
    }

    /// <summary>
    /// Спрашивает «Отложить или отменить?». При «Отложить» ждёт возвращения интернета.
    /// Возвращает <c>true</c>, если подключение вернулось и можно продолжать;
    /// <c>false</c>, если пользователь отменил или остановил удаление.
    /// </summary>
    private async Task<bool> HandleConnectionLostAsync(CancellationToken ct)
    {
        _deferAnswer = new TaskCompletionSource<bool>();
        IsConnectionLost = true;

        // Если нажали «Остановить» или «Отменить», токен отменяется, и вопрос закрывается ответом «нет».
        bool defer;
        using (ct.Register(() => _deferAnswer.TrySetResult(false)))
        {
            defer = await _deferAnswer.Task;
        }

        IsConnectionLost = false;
        if (!defer)
        {
            return false;
        }

        IsWaitingForConnection = true;
        try
        {
            return await WaitForConnectionAsync(ct);
        }
        finally
        {
            IsWaitingForConnection = false;
        }
    }

    /// <summary>
    /// Ждёт, пока вернётся интернет: раз в несколько секунд делает дешёвый запрос
    /// <c>GET /user</c>. Кнопка «Повторить сейчас» пропускает паузу. Возвращает <c>false</c>, если остановили.
    /// </summary>
    private async Task<bool> WaitForConnectionAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            // Пауза между проверками. «Повторить сейчас» отменяет только саму паузу.
            _retryNow = new CancellationTokenSource();
            using (CancellationTokenSource pause = CancellationTokenSource.CreateLinkedTokenSource(ct, _retryNow.Token))
            {
                try
                {
                    await Task.Delay(_checkInterval, pause.Token);
                }
                catch (OperationCanceledException)
                {
                    // Пауза прервана: либо «Повторить сейчас», либо остановка (её проверит while).
                }
            }

            if (ct.IsCancellationRequested)
            {
                break;
            }

            try
            {
                await _gitHub.GetCurrentUserAsync(_token, ct);
                return true;
            }
            catch (GitHubApiException ex) when (ex.IsNetworkError)
            {
                // Интернета всё ещё нет — ждём дальше.
            }
            catch (GitHubApiException)
            {
                // GitHub ответил (пусть даже ошибкой), значит, связь есть. Остальное покажет само удаление.
                return true;
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        return false;
    }

    /// <summary>Команда «Отложить»: не терять очередь, ждать интернет и продолжить сами.</summary>
    [RelayCommand]
    private void Defer()
    {
        _deferAnswer?.TrySetResult(true);
    }

    /// <summary>Команда «Отменить» (при потере интернета): прекращает удаление, остальные репозитории пропускаются.</summary>
    [RelayCommand]
    private void CancelAfterConnectionLost()
    {
        if (!IsConnectionLost)
        {
            return;
        }

        _skipReason = "Удаление отменено: нет подключения к интернету.";
        _cancellation?.Cancel();
    }

    /// <summary>Команда «Повторить сейчас»: проверить интернет, не дожидаясь следующей проверки.</summary>
    [RelayCommand]
    private void RetryNow()
    {
        _retryNow?.Cancel();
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

    /// <summary>
    /// Команда «Сохранить отчёт»: собирает отчёт об этой операции из журнала
    /// (сколько удалено, сколько с ошибкой, сколько пропущено и какие) и сохраняет его в текстовый файл.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private async Task SaveReportAsync()
    {
        string fileName = $"GitSynchron_отчёт_{DateTime.Now:yyyy-MM-dd_HH-mm}.txt";
        string? path = await _files.PickSaveFileAsync("Сохранить отчёт", fileName, "Текстовый файл", "*.txt");
        if (path == null)
        {
            return;
        }

        try
        {
            OperationSummary summary = await _journal.GetOperationSummaryAsync(OperationId);
            string text = summary.ToReportText();

            // Кодировка UTF-8 с BOM, чтобы Блокнот и Excel правильно показали русский текст.
            await File.WriteAllTextAsync(path, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            ReportStatus = $"Отчёт сохранён: {path}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ReportStatus = "Не удалось сохранить отчёт: " + ex.Message;
        }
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

    /// <summary>
    /// Записывает результат по одному репозиторию: строка в отчёте на экране и запись в журнале.
    /// Так в журнал попадает каждый репозиторий операции: удалённый, с ошибкой или пропущенный.
    /// </summary>
    private async Task RecordAsync(Repo repo, DeletionStatus status, string? error)
    {
        AddResult(repo, status, error);

        if (status == DeletionStatus.Skipped)
        {
            await _journal.LogDeleteSkippedAsync(_account, repo.FullName, OperationId, error ?? "Пропущен.");
        }
        else
        {
            // Для удалённого error равен null — запись будет «Успех», иначе «Ошибка» с текстом.
            await _journal.LogDeleteAsync(_account, repo.FullName, OperationId, error);
        }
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
        PendingCount = TotalCount - ProcessedCount;
        ProgressPercent = ProcessedCount * 100.0 / TotalCount;
    }
}
