namespace GitSynchron.Core.Models.Journal;

/// <summary>Одна запись журнала: кто, когда, что сделал и чем это закончилось.</summary>
public sealed class LogEntry
{
    /// <summary>Номер записи. Его назначает база данных при добавлении.</summary>
    public long Id { get; init; }

    /// <summary>Дата и время действия.</summary>
    public DateTimeOffset Timestamp { get; init; }

    /// <summary>Логин аккаунта GitHub, под которым выполнено действие.</summary>
    public string Account { get; init; } = string.Empty;

    /// <summary>
    /// Репозиторий в формате <c>владелец/имя</c>; <c>null</c> для действий,
    /// не связанных с одним репозиторием (вход, загрузка списка).
    /// </summary>
    public string? Repository { get; init; }

    /// <summary>Что было сделано.</summary>
    public LogAction Action { get; init; }

    /// <summary>Успех, ошибка или «пропущен».</summary>
    public LogResult Result { get; init; }

    /// <summary>Текст ошибки или причина пропуска; <c>null</c>, если действие прошло успешно.</summary>
    public string? ErrorMessage { get; init; }

    /// <summary>
    /// Номер операции удаления. Все репозитории, удалённые за один запуск удаления,
    /// получают один и тот же номер, и по нему можно собрать отчёт об этой операции.
    /// Для входа и загрузки списка — <c>null</c>.
    /// </summary>
    public Guid? OperationId { get; init; }

    /// <summary>Действие по-русски, для таблицы и CSV.</summary>
    public string ActionText => Action switch
    {
        LogAction.Login => "Вход",
        LogAction.LoadRepos => "Загрузка списка",
        LogAction.Delete => "Удаление",
        _ => Action.ToString(),
    };

    /// <summary>Время действия по местным часам пользователя (в базе оно хранится в UTC).</summary>
    public DateTimeOffset LocalTime => Timestamp.ToLocalTime();

    /// <summary>Действие закончилось успехом (для бейджа в таблице журнала).</summary>
    public bool IsSuccess => Result == LogResult.Success;

    /// <summary>Действие закончилось ошибкой (для красного бейджа).</summary>
    public bool IsError => Result == LogResult.Error;

    /// <summary>Действие пропущено (для серого бейджа).</summary>
    public bool IsSkipped => Result == LogResult.Skipped;

    /// <summary>Результат по-русски, для таблицы и CSV.</summary>
    public string ResultText => Result switch
    {
        LogResult.Success => "Успех",
        LogResult.Error => "Ошибка",
        LogResult.Skipped => "Пропущен",
        _ => Result.ToString(),
    };
}
