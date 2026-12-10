using GitSynchron.Core.Models.Journal;
using static GitSynchron.Tests.Journal.JournalTestData;

namespace GitSynchron.Tests.Journal;

/// <summary>Тесты отчёта об одной операции удаления (<see cref="OperationSummary"/>).</summary>
public sealed class OperationSummaryTests
{
    private static readonly Guid Operation = Guid.NewGuid();

    [Fact]
    public void FromEntries_SplitsDeletedFailedSkipped_AndIgnoresOtherEntries()
    {
        var entries = new[]
        {
            Entry(Local(12, 5, 10, 3), "me/c", operationId: Operation),
            Entry(Local(12, 5, 10, 1), "me/a", operationId: Operation),
            Entry(Local(12, 5, 10, 2), "me/b", LogResult.Error, "Нет прав", operationId: Operation),
            Entry(Local(12, 5, 10, 4), "me/d", LogResult.Skipped, "Удаление остановлено пользователем.", operationId: Operation),
            Entry(Local(12, 5, 10, 0), "me/z", operationId: Guid.NewGuid()),               // другая операция
            Entry(Local(12, 5, 9, 59), null, action: LogAction.Login, operationId: Operation), // не удаление
        };

        var summary = OperationSummary.FromEntries(Operation, entries);

        Assert.Equal(new[] { "me/a", "me/c" }, summary.Deleted.Select(e => e.Repository)); // по времени
        Assert.Equal("me/b", Assert.Single(summary.Failed).Repository);
        Assert.Equal("me/d", Assert.Single(summary.Skipped).Repository);
        Assert.Equal((2, 1, 1), (summary.DeletedCount, summary.FailedCount, summary.SkippedCount));
        Assert.Equal("me", summary.Account);
        Assert.Equal(Local(12, 5, 10, 1), summary.StartedAt);
    }

    [Fact]
    public void ToReportText_ListsCountsAndRepositories()
    {
        var entries = new[]
        {
            Entry(Local(12, 5, 10, 1), "me/a", operationId: Operation),
            Entry(Local(12, 5, 10, 2), "me/b", LogResult.Error, "Нет прав", operationId: Operation),
            Entry(Local(12, 5, 10, 3), "me/c", LogResult.Skipped, "Удаление остановлено пользователем.", operationId: Operation),
        };

        string text = OperationSummary.FromEntries(Operation, entries).ToReportText();

        Assert.Contains("Аккаунт: me", text);
        Assert.Contains("Начало: 05.12.2026 10:01:00", text);
        Assert.Contains(Operation.ToString(), text);
        Assert.Contains("Удалено: 1", text);
        Assert.Contains("С ошибкой: 1", text);
        Assert.Contains("Пропущено: 1", text);
        Assert.Contains("  me/a", text);
        Assert.Contains("me/b — Нет прав", text);
        Assert.Contains("me/c — Удаление остановлено пользователем.", text);
    }

    [Fact]
    public void NoEntries_GivesZeroReport()
    {
        var summary = OperationSummary.FromEntries(Operation, Array.Empty<LogEntry>());

        Assert.Equal(0, summary.DeletedCount + summary.FailedCount + summary.SkippedCount);
        Assert.Null(summary.StartedAt);
        Assert.DoesNotContain("Удалены:", summary.ToReportText());
    }

    [Fact]
    public void LogEntry_TextsAreRussian()
    {
        Assert.Equal("Вход", Entry(Local(1, 1), action: LogAction.Login).ActionText);
        Assert.Equal("Загрузка списка", Entry(Local(1, 1), action: LogAction.LoadRepos).ActionText);
        Assert.Equal("Удаление", Entry(Local(1, 1)).ActionText);
        Assert.Equal("Успех", Entry(Local(1, 1)).ResultText);
        Assert.Equal("Ошибка", Entry(Local(1, 1), result: LogResult.Error).ResultText);
        Assert.Equal("Пропущен", Entry(Local(1, 1), result: LogResult.Skipped).ResultText);
    }
}
