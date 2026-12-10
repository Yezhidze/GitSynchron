namespace GitSynchron.App.Models;

/// <summary>Чем закончилась попытка удалить один репозиторий.</summary>
public enum DeletionStatus
{
    /// <summary>Репозиторий удалён.</summary>
    Deleted,

    /// <summary>GitHub вернул ошибку, репозиторий не удалён.</summary>
    Failed,

    /// <summary>Пользователь нажал «Остановить», до репозитория дело не дошло.</summary>
    Skipped,
}

/// <summary>Строка итогового отчёта об удалении.</summary>
/// <param name="FullName">Полное имя репозитория (владелец/имя).</param>
/// <param name="Status">Результат.</param>
/// <param name="Error">Причина ошибки или пропуска; <c>null</c>, если удалён успешно.</param>
public sealed record DeletionResult(string FullName, DeletionStatus Status, string? Error)
{
    /// <summary>Результат по-русски, для таблицы отчёта.</summary>
    public string StatusText => Status switch
    {
        DeletionStatus.Deleted => "Удалён",
        DeletionStatus.Failed => "Ошибка",
        _ => "Пропущен",
    };
}
