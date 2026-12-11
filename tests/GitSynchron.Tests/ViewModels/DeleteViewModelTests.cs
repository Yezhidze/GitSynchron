using System.Text;
using GitSynchron.App.Models;
using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Models.Journal;
using GitSynchron.Core.Services;
using GitSynchron.Tests.Fakes;
using static GitSynchron.Tests.Fakes.TestHelpers;

namespace GitSynchron.Tests.ViewModels;

/// <summary>
/// Тесты экрана удаления: удаление по одному, ошибки, «Остановить», запись каждого репозитория
/// в журнал с общим номером операции и кнопка «Сохранить отчёт».
/// </summary>
public sealed class DeleteViewModelTests
{
    private readonly FakeGitHubService _gitHub = new();
    private readonly FakeLogRepository _log = new();

    [Fact]
    public async Task DeletesAll_OneByOne_WithSummary()
    {
        var vm = CreateDeleteViewModel(_gitHub, Repos("a", "b"), _log);

        await vm.StartCommand.ExecuteAsync(null);

        Assert.Equal(new[] { "me/a", "me/b" }, _gitHub.Deleted);
        Assert.Equal(2, vm.DeletedCount);
        Assert.Equal(100, vm.ProgressPercent);
        Assert.True(vm.IsFinished);
        Assert.False(vm.IsRunning);
        Assert.Equal("Удалено: 2, с ошибкой: 0, пропущено: 0.", vm.Summary);
    }

    [Fact]
    public async Task Error_IsShownWithReason_AndDeletionContinues()
    {
        _gitHub.DeleteErrors["a"] = new GitHubApiException("Нет прав на удаление", 403);
        var vm = CreateDeleteViewModel(_gitHub, Repos("a", "b"), _log);

        await vm.StartCommand.ExecuteAsync(null);

        Assert.Equal(1, vm.FailedCount);
        Assert.Equal(1, vm.DeletedCount);
        Assert.Equal(DeletionStatus.Failed, vm.Results[0].Status);
        Assert.Equal("Нет прав на удаление", vm.Results[0].Error);
    }

    [Fact]
    public async Task Stop_FinishesCurrent_AndSkipsTheRest()
    {
        var vm = CreateDeleteViewModel(_gitHub, Repos("a", "b", "c", "d"), _log);
        _gitHub.OnDelete = name =>
        {
            if (name == "b")
            {
                vm.StopCommand.Execute(null);
            }
        };

        await vm.StartCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.DeletedCount);
        Assert.Equal(2, vm.SkippedCount);
        Assert.Equal(DeletionStatus.Skipped, vm.Results[3].Status);
        Assert.True(vm.BackCommand.CanExecute(null));
        Assert.False(vm.StopCommand.CanExecute(null));
    }

    [Fact]
    public async Task EveryRepo_IsWrittenToJournal_WithOneOperationId()
    {
        _gitHub.DeleteErrors["b"] = new GitHubApiException("Нет прав на удаление", 403);
        var vm = CreateDeleteViewModel(_gitHub, Repos("a", "b", "c"), _log);

        await vm.StartCommand.ExecuteAsync(null);

        Assert.Equal(new[] { "me/a", "me/b", "me/c" }, _log.Entries.Select(e => e.Repository));
        Assert.Equal(new[] { LogResult.Success, LogResult.Error, LogResult.Success }, _log.Entries.Select(e => e.Result));
        Assert.Equal("Нет прав на удаление", _log.Entries[1].ErrorMessage);
        Assert.All(_log.Entries, e =>
        {
            Assert.Equal(LogAction.Delete, e.Action);
            Assert.Equal("me", e.Account);
            Assert.Equal(vm.OperationId, e.OperationId);
        });
    }

    [Fact]
    public async Task SkippedRepos_AreWrittenToJournal_AsSkipped()
    {
        var vm = CreateDeleteViewModel(_gitHub, Repos("a", "b", "c"), _log);
        _gitHub.OnDelete = name =>
        {
            if (name == "a")
            {
                vm.StopCommand.Execute(null);
            }
        };

        await vm.StartCommand.ExecuteAsync(null);

        Assert.Equal(3, _log.Entries.Count);
        Assert.Equal(LogResult.Success, _log.Entries[0].Result);
        Assert.Equal(LogResult.Skipped, _log.Entries[1].Result);
        Assert.Equal("Удаление остановлено пользователем.", _log.Entries[1].ErrorMessage);
        Assert.Equal(LogResult.Skipped, _log.Entries[2].Result);
    }

    [Fact]
    public void EachRun_GetsItsOwnOperationId()
    {
        var first = CreateDeleteViewModel(_gitHub, Repos("a"));
        var second = CreateDeleteViewModel(_gitHub, Repos("a"));

        Assert.NotEqual(Guid.Empty, first.OperationId);
        Assert.NotEqual(first.OperationId, second.OperationId);
    }

    [Fact]
    public async Task JournalFailure_DoesNotBreakDeletion()
    {
        _log.ThrowOnAdd = true;
        var vm = CreateDeleteViewModel(_gitHub, Repos("a", "b"), _log);

        await vm.StartCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.DeletedCount);
        Assert.True(vm.IsFinished);
    }

    [Fact]
    public async Task SaveReport_WritesSummaryFromJournal_ToUtf8FileWithBom()
    {
        _gitHub.DeleteErrors["b"] = new GitHubApiException("Нет прав", 403);
        string path = Path.Combine(Path.GetTempPath(), "gs-report-" + Guid.NewGuid().ToString("N") + ".txt");
        var files = new FakeFileDialogService { PathToReturn = path };
        var vm = CreateDeleteViewModel(_gitHub, Repos("a", "b", "c"), _log, files);
        Assert.False(vm.IsFinished);

        await vm.StartCommand.ExecuteAsync(null);
        await vm.SaveReportCommand.ExecuteAsync(null);

        try
        {
            byte[] bytes = File.ReadAllBytes(path);
            Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());
            string text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            Assert.Contains("Удалено: 2", text);
            Assert.Contains("С ошибкой: 1", text);
            Assert.Contains("me/b — Нет прав", text);
            Assert.Contains(vm.OperationId.ToString(), text);
            Assert.Equal("Отчёт сохранён: " + path, vm.ReportStatus);
            Assert.Equal("*.txt", files.LastPattern);
            Assert.StartsWith("GitSynchron_отчёт_", files.LastSuggestedName);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task SaveReport_Cancelled_DoesNothing_AndBadPath_ShowsMessage()
    {
        var files = new FakeFileDialogService { PathToReturn = null };
        var vm = CreateDeleteViewModel(_gitHub, Repos("a"), _log, files);
        await vm.StartCommand.ExecuteAsync(null);

        await vm.SaveReportCommand.ExecuteAsync(null);
        Assert.Null(vm.ReportStatus);

        files.PathToReturn = Path.Combine(Path.GetTempPath(), "no-such-folder-" + Guid.NewGuid().ToString("N"), "x.txt");
        await vm.SaveReportCommand.ExecuteAsync(null);
        Assert.StartsWith("Не удалось сохранить отчёт", vm.ReportStatus);
    }
}
