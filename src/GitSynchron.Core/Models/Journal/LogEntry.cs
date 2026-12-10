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

    /// <summary>Успех или ошибка.</summary>
    public LogResult Result { get; init; }

    /// <summary>Текст ошибки; <c>null</c>, если действие прошло успешно.</summary>
    public string? ErrorMessage { get; init; }

    /// <summary>Действие по-русски, для таблицы и CSV.</summary>
    public string ActionText => Action switch
    {
        LogAction.Login => "Вход",
        LogAction.LoadRepos => "Загрузка списка",
        LogAction.Delete => "Удаление",
        _ => Action.ToString(),
    };

    /// <summary>Результат по-русски, для таблицы и CSV.</summary>
    public string ResultText => Result == LogResult.Success ? "Успех" : "Ошибка";
}
