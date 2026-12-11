using System.Text;

namespace GitSynchron.Core.Models.Journal;

/// <summary>
/// Отчёт об одной операции удаления: сколько репозиториев удалено, сколько с ошибкой, сколько пропущено и какие именно.
/// Собирается из записей журнала с одним <see cref="LogEntry.OperationId"/>.
/// </summary>
public sealed class OperationSummary
{
    private OperationSummary(Guid operationId, string account, DateTimeOffset? startedAt,
        IReadOnlyList<LogEntry> deleted, IReadOnlyList<LogEntry> failed, IReadOnlyList<LogEntry> skipped)
    {
        OperationId = operationId;
        Account = account;
        StartedAt = startedAt;
        Deleted = deleted;
        Failed = failed;
        Skipped = skipped;
    }

    /// <summary>Номер операции.</summary>
    public Guid OperationId { get; }

    /// <summary>Аккаунт, под которым шло удаление (пусто, если записей нет).</summary>
    public string Account { get; }

    /// <summary>Время первой записи операции; <c>null</c>, если записей нет.</summary>
    public DateTimeOffset? StartedAt { get; }

    /// <summary>Успешно удалённые репозитории.</summary>
    public IReadOnlyList<LogEntry> Deleted { get; }

    /// <summary>Репозитории, которые удалить не удалось (с текстом ошибки).</summary>
    public IReadOnlyList<LogEntry> Failed { get; }

    /// <summary>Репозитории, до которых удаление не дошло (остановка или нет интернета), с причиной.</summary>
    public IReadOnlyList<LogEntry> Skipped { get; }

    /// <summary>Сколько репозиториев удалено.</summary>
    public int DeletedCount => Deleted.Count;

    /// <summary>Сколько репозиториев не удалось удалить.</summary>
    public int FailedCount => Failed.Count;

    /// <summary>Сколько репозиториев пропущено.</summary>
    public int SkippedCount => Skipped.Count;

    /// <summary>Собирает отчёт из записей журнала. Записи других операций и других действий игнорируются.</summary>
    /// <param name="operationId">Номер операции.</param>
    /// <param name="entries">Записи журнала (в любом порядке).</param>
    public static OperationSummary FromEntries(Guid operationId, IEnumerable<LogEntry> entries)
    {
        var deleted = new List<LogEntry>();
        var failed = new List<LogEntry>();
        var skipped = new List<LogEntry>();

        // Порядок как при удалении: от старых записей к новым.
        foreach (LogEntry entry in entries.Where(e => e.OperationId == operationId && e.Action == LogAction.Delete)
                     .OrderBy(e => e.Timestamp).ThenBy(e => e.Id))
        {
            if (entry.Result == LogResult.Success)
            {
                deleted.Add(entry);
            }
            else if (entry.Result == LogResult.Skipped)
            {
                skipped.Add(entry);
            }
            else
            {
                failed.Add(entry);
            }
        }

        LogEntry? first = deleted.Concat(failed).Concat(skipped).OrderBy(e => e.Timestamp).FirstOrDefault();
        return new OperationSummary(operationId, first?.Account ?? string.Empty, first?.Timestamp, deleted, failed, skipped);
    }

    /// <summary>Текст отчёта для сохранения в файл или показа пользователю.</summary>
    public string ToReportText()
    {
        var text = new StringBuilder();
        text.AppendLine("Отчёт об удалении репозиториев GitHub");
        text.AppendLine($"Аккаунт: {Account}");
        if (StartedAt != null)
        {
            text.AppendLine($"Начало: {StartedAt.Value.ToLocalTime():dd.MM.yyyy HH:mm:ss}");
        }

        text.AppendLine($"Номер операции: {OperationId}");
        text.AppendLine();
        text.AppendLine($"Удалено: {DeletedCount}");
        text.AppendLine($"С ошибкой: {FailedCount}");
        text.AppendLine($"Пропущено: {SkippedCount}");

        if (DeletedCount > 0)
        {
            text.AppendLine();
            text.AppendLine("Удалены:");
            foreach (LogEntry entry in Deleted)
            {
                text.AppendLine($"  {entry.Repository}");
            }
        }

        if (FailedCount > 0)
        {
            text.AppendLine();
            text.AppendLine("Не удалось удалить:");
            foreach (LogEntry entry in Failed)
            {
                text.AppendLine($"  {entry.Repository} — {entry.ErrorMessage}");
            }
        }

        if (SkippedCount > 0)
        {
            text.AppendLine();
            text.AppendLine("Пропущены (остались на GitHub):");
            foreach (LogEntry entry in Skipped)
            {
                text.AppendLine($"  {entry.Repository} — {entry.ErrorMessage}");
            }
        }

        return text.ToString();
    }
}
