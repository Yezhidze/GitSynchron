namespace GitSynchron.Core.Models.Journal;

/// <summary>Какое действие записано в журнал.</summary>
public enum LogAction
{
    /// <summary>Вход по токену.</summary>
    Login,

    /// <summary>Загрузка списка репозиториев.</summary>
    LoadRepos,

    /// <summary>Удаление репозитория.</summary>
    Delete,
}
