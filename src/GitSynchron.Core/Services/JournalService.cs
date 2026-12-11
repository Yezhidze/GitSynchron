using GitSynchron.Core.Abstractions.Journal;
using GitSynchron.Core.Models.Journal;

namespace GitSynchron.Core.Services;

/// <summary>
/// Удобные методы для записи в журнал из программы: вход, загрузка списка, удаление.
/// Сбой журнала (например, база занята) никогда не ломает основную работу: ошибка записи просто игнорируется.
/// </summary>
public sealed class JournalService
{
    /// <summary>Имя аккаунта в записи о неудачном входе: токен не прошёл проверку, логин неизвестен.</summary>
    public const string UnknownAccount = "(неизвестно)";

    private readonly ILogRepository _log;

    /// <summary>Создаёт сервис. <see cref="ILogRepository"/> передаёт DI-контейнер.</summary>
    /// <param name="log">Хранилище журнала.</param>
    public JournalService(ILogRepository log)
    {
        _log = log;
    }

    /// <summary>Записывает попытку входа. Если <paramref name="error"/> пустой — вход успешный.</summary>
    /// <param name="account">Логин; для неудачного входа можно передать <c>null</c>.</param>
    /// <param name="error">Текст ошибки или <c>null</c>.</param>
    public Task LogLoginAsync(string? account, string? error)
    {
        return AddAsync(LogAction.Login, account ?? UnknownAccount, null, null, error);
    }

    /// <summary>Записывает загрузку списка репозиториев.</summary>
    /// <param name="account">Логин вошедшего пользователя.</param>
    /// <param name="error">Текст ошибки или <c>null</c>, если загрузка удалась.</param>
    public Task LogLoadReposAsync(string account, string? error)
    {
        return AddAsync(LogAction.LoadRepos, account, null, null, error);
    }

    /// <summary>Записывает удаление одного репозитория.</summary>
    /// <param name="account">Логин вошедшего пользователя.</param>
    /// <param name="repository">Репозиторий в формате <c>владелец/имя</c>.</param>
    /// <param name="operationId">Номер операции удаления.</param>
    /// <param name="error">Текст ошибки или <c>null</c>, если репозиторий удалён.</param>
    public Task LogDeleteAsync(string account, string repository, Guid operationId, string? error)
    {
        return AddAsync(LogAction.Delete, account, repository, operationId, error);
    }

    /// <summary>
    /// Записывает пропущенный репозиторий: удаление остановлено или пропал интернет.
    /// Так в журнале остаётся след о каждом репозитории операции, а не только об удалённых.
    /// </summary>
    /// <param name="account">Логин вошедшего пользователя.</param>
    /// <param name="repository">Репозиторий в формате <c>владелец/имя</c>.</param>
    /// <param name="operationId">Номер операции удаления.</param>
    /// <param name="reason">Почему репозиторий пропущен.</param>
    public Task LogDeleteSkippedAsync(string account, string repository, Guid operationId, string reason)
    {
        return AddAsync(LogAction.Delete, account, repository, operationId, reason, LogResult.Skipped);
    }

    /// <summary>Собирает отчёт об одной операции удаления из записей журнала.</summary>
    /// <param name="operationId">Номер операции.</param>
    /// <param name="ct">Токен отмены операции.</param>
    public async Task<OperationSummary> GetOperationSummaryAsync(Guid operationId, CancellationToken ct = default)
    {
        IReadOnlyList<LogEntry> entries = await _log.GetOperationEntriesAsync(operationId, ct);
        return OperationSummary.FromEntries(operationId, entries);
    }

    private async Task AddAsync(LogAction action, string account, string? repository, Guid? operationId, string? error,
        LogResult? result = null)
    {
        var entry = new LogEntry
        {
            Timestamp = DateTimeOffset.UtcNow,
            Account = account,
            Repository = repository,
            Action = action,
            // Если результат не указан явно: нет текста ошибки — успех, есть — ошибка.
            Result = result ?? (error == null ? LogResult.Success : LogResult.Error),
            ErrorMessage = error,
            OperationId = operationId,
        };

        try
        {
            await _log.AddEntryAsync(entry);
        }
        catch (Exception)
        {
            // Журнал вспомогательный: если запись не удалась, удаление и вход всё равно должны работать.
        }
    }
}
