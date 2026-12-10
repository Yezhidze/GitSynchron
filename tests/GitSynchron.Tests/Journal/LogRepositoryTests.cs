using GitSynchron.Core.Models.Journal;
using GitSynchron.Infrastructure.Persistence;
using static GitSynchron.Tests.Journal.JournalTestData;

namespace GitSynchron.Tests.Journal;

/// <summary>
/// Тесты <see cref="LogRepository"/> на базе SQLite в памяти (см. <see cref="InMemoryLogDatabase"/>):
/// запись, чтение, порядок, номер операции и защита от SQL-инъекций.
/// </summary>
public sealed class LogRepositoryTests : IDisposable
{
    private readonly InMemoryLogDatabase _database = new();
    private readonly LogRepository _repository;

    public LogRepositoryTests()
    {
        _repository = _database.CreateRepository();
    }

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task EmptyJournal_ReturnsEmptyList()
    {
        Assert.Empty(await _repository.GetEntriesAsync());
    }

    [Fact]
    public async Task AddAndGet_KeepsAllFields_NewestFirst()
    {
        var older = Local(12, 1, 10);
        var newer = older.AddHours(1);
        var operation = Guid.NewGuid();
        await _repository.AddEntryAsync(Entry(older, "me/old", operationId: operation));
        await _repository.AddEntryAsync(Entry(newer, null, LogResult.Error, "Токен неверный", action: LogAction.Login));

        var list = await _repository.GetEntriesAsync();

        Assert.Equal(2, list.Count);
        Assert.Equal(LogAction.Login, list[0].Action);                 // новая запись первой
        Assert.Equal(LogResult.Error, list[0].Result);
        Assert.Null(list[0].Repository);
        Assert.Equal("Токен неверный", list[0].ErrorMessage);
        Assert.Equal(newer.UtcDateTime, list[0].Timestamp.UtcDateTime);
        Assert.Null(list[0].OperationId);
        Assert.Equal("me/old", list[1].Repository);
        Assert.Equal(operation, list[1].OperationId);
        Assert.True(list[1].Id > 0);
        Assert.NotEqual(list[0].Id, list[1].Id);
    }

    [Fact]
    public async Task SkippedResult_IsStoredAndReadBack()
    {
        await _repository.AddEntryAsync(Entry(Local(12, 1), result: LogResult.Skipped, error: "Удаление остановлено пользователем."));

        var entry = Assert.Single(await _repository.GetEntriesAsync());

        Assert.Equal(LogResult.Skipped, entry.Result);
        Assert.Equal("Пропущен", entry.ResultText);
    }

    [Fact]
    public async Task QuotesAndSql_InText_AreStoredAsPlainText()
    {
        const string evil = "x'); DROP TABLE Log;-- \"quoted\"";

        await _repository.AddEntryAsync(Entry(Local(12, 1), result: LogResult.Error, error: evil));

        Assert.Equal(evil, Assert.Single(await _repository.GetEntriesAsync()).ErrorMessage);
    }

    [Fact]
    public async Task OperationEntries_OnlyThatOperation_OldestFirst()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        await _repository.AddEntryAsync(Entry(Local(12, 1, 10), "me/a1", operationId: a));
        await _repository.AddEntryAsync(Entry(Local(12, 1, 11), "me/b1", operationId: b));
        await _repository.AddEntryAsync(Entry(Local(12, 1, 12), "me/a2", LogResult.Error, "x", operationId: a));
        await _repository.AddEntryAsync(Entry(Local(12, 1, 13), null, action: LogAction.Login));

        var entries = await _repository.GetOperationEntriesAsync(a);

        Assert.Equal(new[] { "me/a1", "me/a2" }, entries.Select(e => e.Repository));
        Assert.Empty(await _repository.GetOperationEntriesAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task CancelledToken_StopsReading()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _repository.GetEntriesAsync(cts.Token));
    }

    [Fact]
    public void EmptyConnectionString_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => new LogRepository(" "));
    }
}
