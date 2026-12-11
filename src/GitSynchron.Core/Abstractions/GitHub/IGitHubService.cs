using GitSynchron.Core.Models.GitHub;

namespace GitSynchron.Core.Abstractions.GitHub;

/// <summary>
/// Сервис для работы с GitHub REST API: проверка токена, список и удаление репозиториев.
/// Токен передаётся в каждый метод, потому что пользователь вводит его в окне входа.
/// </summary>
public interface IGitHubService
{
    /// <summary>
    /// Возвращает владельца токена. Так проверяется, что токен рабочий. Заодно в результат попадают
    /// срок действия и права токена из заголовков ответа (<c>TokenExpiresAt</c>, <c>TokenScopes</c>).
    /// </summary>
    /// <param name="token">Персональный токен доступа GitHub.</param>
    /// <param name="ct">Токен отмены операции.</param>
    /// <exception cref="Exceptions.GitHubApiException">Токен неверный или GitHub вернул ошибку.</exception>
    Task<GitHubUser> GetCurrentUserAsync(string token, CancellationToken ct = default);

    /// <summary>Возвращает все репозитории, доступные токену: личные, приватные и организаций.</summary>
    /// <param name="token">Персональный токен доступа GitHub.</param>
    /// <param name="ct">Токен отмены операции.</param>
    /// <exception cref="Exceptions.GitHubApiException">GitHub вернул ошибку или нет сети.</exception>
    Task<IReadOnlyList<Repo>> GetRepositoriesAsync(string token, CancellationToken ct = default);

    /// <summary>Удаляет репозиторий. Операция необратима.</summary>
    /// <param name="token">Персональный токен доступа с правом <c>delete_repo</c>.</param>
    /// <param name="owner">Логин владельца репозитория.</param>
    /// <param name="name">Короткое имя репозитория.</param>
    /// <param name="ct">Токен отмены операции.</param>
    /// <exception cref="Exceptions.GitHubApiException">Нет прав, репозиторий не найден или другая ошибка.</exception>
    Task DeleteRepositoryAsync(string token, string owner, string name, CancellationToken ct = default);
}
