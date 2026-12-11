using GitSynchron.Core.Abstractions.Journal;
using GitSynchron.Core.Models.Journal;

namespace GitSynchron.Tests.Fakes;

/// <summary>Журнал в памяти (обычный список) для тестов view-моделей и <c>JournalService</c>.</summary>
public sealed class FakeLogRepository : ILogRepository
{
    /// <summary>Все добавленные записи в порядке добавления.</summary>
    public List<LogEntry> Entries { get; } = new();

    /// <summary>Если <c>true</c>, запись в журнал падает с ошибкой (как занятая база).</summary>
    public bool ThrowOnAdd { get; set; }

    /// <inheritdoc />
    public Task AddEntryAsync(LogEntry entry, CancellationToken ct = default)
    {
        if (ThrowOnAdd)
        {
            throw new IOException("База занята");
        }

        lock (Entries)
        {
            Entries.Add(new LogEntry
            {
                Id = Entries.Count + 1,
                Timestamp = entry.Timestamp,
                Account = entry.Account,
                Repository = entry.Repository,
                Action = entry.Action,
                Result = entry.Result,
                ErrorMessage = entry.ErrorMessage,
                OperationId = entry.OperationId,
            });
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<LogEntry>> GetEntriesAsync(CancellationToken ct = default)
    {
        List<LogEntry> newestFirst = Entries.OrderByDescending(e => e.Timestamp).ThenByDescending(e => e.Id).ToList();
        return Task.FromResult<IReadOnlyList<LogEntry>>(newestFirst);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<LogEntry>> GetOperationEntriesAsync(Guid operationId, CancellationToken ct = default)
    {
        List<LogEntry> entries = Entries.Where(e => e.OperationId == operationId).ToList();
        return Task.FromResult<IReadOnlyList<LogEntry>>(entries);
    }

    /// <inheritdoc />
    public Task<int> ExportCsvAsync(string filePath, CancellationToken ct = default)
    {
        throw new NotSupportedException("Экспорт проверяется на настоящем LogRepository.");
    }

    /// <inheritdoc />
    public Task<int> ExportCsvAsync(string filePath, IReadOnlyList<LogEntry> entries, CancellationToken ct = default)
    {
        throw new NotSupportedException("Экспорт проверяется на настоящем LogRepository.");
    }
}
