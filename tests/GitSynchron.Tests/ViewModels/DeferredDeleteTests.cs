using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Models.Journal;
using GitSynchron.Core.Services;
using GitSynchron.Tests.Fakes;
using static GitSynchron.Tests.Fakes.TestHelpers;

namespace GitSynchron.Tests.ViewModels;

/// <summary>
/// Тесты отложенного удаления: пропал интернет → вопрос «Отложить / Отменить»,
/// ожидание подключения, «Повторить сейчас», «Остановить».
/// </summary>
public sealed class DeferredDeleteTests
{
    private readonly FakeGitHubService _gitHub = new();
    private readonly FakeLogRepository _log = new();

    [Fact]
    public async Task NoInternet_AsksUser_AndDoesNotMarkReposFailed()
    {
        _gitHub.Online = false;
        var vm = CreateDeleteViewModel(_gitHub, Repos("a", "b", "c"), _log);

        Task run = vm.StartCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => vm.IsConnectionLost);

        Assert.True(vm.IsRunning);
        Assert.Equal(0, vm.FailedCount);
        Assert.Empty(vm.Results);
        Assert.Equal(3, vm.PendingCount);

        vm.StopCommand.Execute(null);
        await run;
    }

    [Fact]
    public async Task Defer_WaitsForConnection_AndContinuesByItself()
    {
        _gitHub.DropConnectionBefore = "c";
        var vm = CreateDeleteViewModel(_gitHub, Repos("a", "b", "c", "d", "e"), _log, checkIntervalMs: 40);

        Task run = vm.StartCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => vm.IsConnectionLost);
        Assert.Equal(2, vm.Results.Count);           // a и b уже удалены
        Assert.Equal("me/c", vm.CurrentRepoName);

        vm.DeferCommand.Execute(null);
        await WaitUntilAsync(() => vm.IsWaitingForConnection);
        await Task.Delay(200);
        Assert.True(vm.IsWaitingForConnection);      // интернета нет — всё ещё ждём
        Assert.True(_gitHub.UserChecks >= 2);        // и периодически проверяем

        _gitHub.Online = true;                       // интернет вернулся
        await run;

        Assert.Equal(5, vm.DeletedCount);
        Assert.Equal(0, vm.FailedCount);
        Assert.Equal(new[] { "me/a", "me/b", "me/c", "me/d", "me/e" }, _gitHub.Deleted); // каждый ровно один раз
        Assert.Equal("Удалено: 5, с ошибкой: 0, пропущено: 0.", vm.Summary);
    }

    [Fact]
    public async Task Defer_JournalHasOneSuccessPerRepo_NoNetworkErrors()
    {
        _gitHub.DropConnectionBefore = "b";
        var vm = CreateDeleteViewModel(_gitHub, Repos("a", "b", "c"), _log);

        Task run = vm.StartCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => vm.IsConnectionLost);
        vm.DeferCommand.Execute(null);
        await WaitUntilAsync(() => vm.IsWaitingForConnection);
        _gitHub.Online = true;
        await run;

        Assert.Equal(new[] { "me/a", "me/b", "me/c" }, _log.Entries.Select(e => e.Repository));
        Assert.All(_log.Entries, e => Assert.Equal(LogResult.Success, e.Result));
    }

    [Fact]
    public async Task RetryNow_ChecksImmediately()
    {
        _gitHub.DropConnectionBefore = "b";
        var vm = CreateDeleteViewModel(_gitHub, Repos("a", "b"), _log, checkIntervalMs: 3_600_000);

        Task run = vm.StartCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => vm.IsConnectionLost);
        vm.DeferCommand.Execute(null);
        await WaitUntilAsync(() => vm.IsWaitingForConnection);

        _gitHub.Online = true;
        vm.RetryNowCommand.Execute(null);            // без этой кнопки ждали бы час
        await run;

        Assert.Equal(2, vm.DeletedCount);
    }

    [Fact]
    public async Task Cancel_SkipsRest_AndWritesThemAsSkipped()
    {
        _gitHub.DropConnectionBefore = "b";
        var vm = CreateDeleteViewModel(_gitHub, Repos("a", "b", "c", "d"), _log);

        Task run = vm.StartCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => vm.IsConnectionLost);
        vm.CancelAfterConnectionLostCommand.Execute(null);
        await run;

        Assert.Equal(1, vm.DeletedCount);
        Assert.Equal(0, vm.FailedCount);
        Assert.Equal(3, vm.SkippedCount);
        Assert.Equal("Не удалён: нет подключения к интернету.", vm.Results[1].Error);
        Assert.Equal("Удаление отменено: нет подключения к интернету.", vm.Results[2].Error);
        Assert.Equal(new[] { LogResult.Success, LogResult.Skipped, LogResult.Skipped, LogResult.Skipped },
            _log.Entries.Select(e => e.Result));
    }

    [Fact]
    public async Task Stop_WhileWaiting_StopsChecking()
    {
        _gitHub.DropConnectionBefore = "b";
        var vm = CreateDeleteViewModel(_gitHub, Repos("a", "b", "c"), _log);

        Task run = vm.StartCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => vm.IsConnectionLost);
        vm.DeferCommand.Execute(null);
        await WaitUntilAsync(() => vm.IsWaitingForConnection);
        vm.StopCommand.Execute(null);
        await run;

        Assert.False(vm.IsWaitingForConnection);
        Assert.Equal(1, vm.DeletedCount);
        Assert.Equal(2, vm.SkippedCount);
        int checks = _gitHub.UserChecks;
        await Task.Delay(150);
        Assert.Equal(checks, _gitHub.UserChecks);   // проверки прекратились
    }

    [Fact]
    public async Task Timeout_IsTreatedLikeNoInternet()
    {
        _gitHub.NetworkError = new GitHubApiException(GitHubErrorTranslator.TimeoutMessage, new TaskCanceledException());
        _gitHub.DropConnectionBefore = "a";
        var vm = CreateDeleteViewModel(_gitHub, Repos("a"), _log);

        Task run = vm.StartCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => vm.IsConnectionLost);
        vm.DeferCommand.Execute(null);
        await WaitUntilAsync(() => vm.IsWaitingForConnection);
        _gitHub.Online = true;
        await run;

        Assert.Equal(1, vm.DeletedCount);
    }

    [Fact]
    public async Task OtherErrors_AreFailures_WithoutQuestion()
    {
        _gitHub.DeleteErrors["b"] = new GitHubApiException("Нет прав", 403);
        var vm = CreateDeleteViewModel(_gitHub, Repos("a", "b", "c"), _log);

        await vm.StartCommand.ExecuteAsync(null);

        Assert.False(vm.IsConnectionLost);
        Assert.Equal(2, vm.DeletedCount);
        Assert.Equal(1, vm.FailedCount);
    }
}
