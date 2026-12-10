namespace GitSynchron.Core.Models.Journal;

/// <summary>Чем закончилось записанное действие.</summary>
public enum LogResult
{
    /// <summary>Действие выполнено успешно.</summary>
    Success,

    /// <summary>Действие завершилось ошибкой (текст ошибки лежит в <see cref="LogEntry.ErrorMessage"/>).</summary>
    Error,
}
