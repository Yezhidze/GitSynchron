namespace GitSynchron.Core.Abstractions.Accounts;

/// <summary>
/// Защищённое хранилище токенов: Windows Credential Manager, macOS Keychain или Linux libsecret.
/// Токен хранится под ключом-логином и никогда не записывается в обычные файлы.
/// </summary>
public interface ITokenStore
{
    /// <summary>
    /// Есть ли на этой системе защищённое хранилище. Если <c>false</c>, программа не показывает
    /// флажок «Запомнить токен» и ничего не сохраняет.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>Сохраняет токен для логина; если токен уже был, заменяет его.</summary>
    /// <param name="login">Логин аккаунта GitHub (ключ).</param>
    /// <param name="token">Токен доступа.</param>
    /// <param name="ct">Токен отмены операции.</param>
    Task SaveTokenAsync(string login, string token, CancellationToken ct = default);

    /// <summary>Возвращает токен логина; <c>null</c>, если токена нет.</summary>
    /// <param name="login">Логин аккаунта GitHub (ключ).</param>
    /// <param name="ct">Токен отмены операции.</param>
    Task<string?> GetTokenAsync(string login, CancellationToken ct = default);

    /// <summary>Удаляет токен логина. Если токена нет, ничего не делает.</summary>
    /// <param name="login">Логин аккаунта GitHub (ключ).</param>
    /// <param name="ct">Токен отмены операции.</param>
    Task DeleteTokenAsync(string login, CancellationToken ct = default);
}
