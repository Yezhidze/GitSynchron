using GitSynchron.Core.Models.Journal;
using GitSynchron.Core.Services;
using GitSynchron.Tests.Fakes;

namespace GitSynchron.Tests.Journal;

/// <summary>Тесты <see cref="JournalService"/>: какие записи он создаёт и что сбой базы не ломает программу.</summary>
public sealed class JournalServiceTests
{
    private readonly FakeLogRepository _log = new();
    private readonly JournalService _journal;

    public JournalServiceTests()
    {
        _journal = new JournalService(_log);
    }

    [Fact]
    public async Task CreatesEntriesOfTheRightKind()
    {
        var operation = Guid.NewGuid();

        await _journal.LogLoginAsync(null, "Токен неверный");
        await _journal.LogLoginAsync("me", null);
        await _journal.LogLoadReposAsync("me", "boom");
        await _journal.LogDeleteAsync("me", "me/a", operation, null);
        await _journal.LogDeleteSkippedAsync("me", "me/b", operation, "Удаление остановлено пользователем.");

        var e = _log.Entries;
        Assert.Equal((LogAction.Login, LogResult.Error, JournalService.UnknownAccount), (e[0].Action, e[0].Result, e[0].Account));
        Assert.Equal((LogAction.Login, LogResult.Success, "me"), (e[1].Action, e[1].Result, e[1].Account));
        Assert.Equal((LogAction.LoadRepos, LogResult.Error, "boom"), (e[2].Action, e[2].Result, e[2].ErrorMessage));
        Assert.Equal((LogAction.Delete, LogResult.Success, "me/a", (Guid?)operation), (e[3].Action, e[3].Result, e[3].Repository, e[3].OperationId));
        Assert.Equal((LogResult.Skipped, "me/b", (Guid?)operation), (e[4].Result, e[4].Repository, e[4].OperationId));
        Assert.All(e.Take(3), entry => Assert.Null(entry.OperationId));
        Assert.All(e, entry => Assert.True((DateTimeOffset.UtcNow - entry.Timestamp).Duration() < TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task StorageError_IsIgnored()
    {
        _log.ThrowOnAdd = true;

        await _journal.LogDeleteAsync("me", "me/a", Guid.NewGuid(), null);   // не бросает исключение
        await _journal.LogLoginAsync(null, "x");

        Assert.Empty(_log.Entries);
    }

    [Fact]
    public async Task GetOperationSummary_UsesOnlyThatOperation()
    {
        var operation = Guid.NewGuid();
        await _journal.LogDeleteAsync("me", "me/a", operation, null);
        await _journal.LogDeleteAsync("me", "me/b", operation, "Нет прав");
        await _journal.LogDeleteAsync("me", "me/z", Guid.NewGuid(), null);

        var summary = await _journal.GetOperationSummaryAsync(operation);

        Assert.Equal(1, summary.DeletedCount);
        Assert.Equal(1, summary.FailedCount);
    }
}
