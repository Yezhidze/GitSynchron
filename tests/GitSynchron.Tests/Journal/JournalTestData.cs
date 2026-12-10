using GitSynchron.Core.Models.Journal;

namespace GitSynchron.Tests.Journal;

/// <summary>Короткие способы создать записи журнала для тестов.</summary>
public static class JournalTestData
{
    /// <summary>Момент времени по местным часам (фильтры журнала работают с местной датой).</summary>
    public static DateTimeOffset Local(int month, int day, int hour = 12, int minute = 0)
        => new(new DateTime(2026, month, day, hour, minute, 0, DateTimeKind.Local));

    /// <summary>Запись журнала; по умолчанию — успешное удаление репозитория <c>me/r</c>.</summary>
    public static LogEntry Entry(DateTimeOffset time, string? repository = "me/r", LogResult result = LogResult.Success,
        string? error = null, string account = "me", LogAction action = LogAction.Delete, Guid? operationId = null) => new()
    {
        Timestamp = time,
        Account = account,
        Repository = repository,
        Action = action,
        Result = result,
        ErrorMessage = error,
        OperationId = operationId,
    };
}
