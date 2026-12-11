using GitSynchron.Core.Abstractions.Accounts;

namespace GitSynchron.Infrastructure.Secrets;

/// <summary>
/// «Пустое» хранилище для систем без защищённого хранилища. Ничего не сохраняет,
/// а <see cref="IsSupported"/> равно <c>false</c>, поэтому флажок «Запомнить токен» не показывается.
/// Токен не пишем в обычный файл даже «на всякий случай»: это небезопасно.
/// </summary>
public sealed class UnsupportedTokenStore : ITokenStore
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public Task SaveTokenAsync(string login, string token, CancellationToken ct = default) =>
        throw new PlatformNotSupportedException("На этой системе нет защищённого хранилища для токена.");

    /// <inheritdoc />
    public Task<string?> GetTokenAsync(string login, CancellationToken ct = default) =>
        Task.FromResult<string?>(null);

    /// <inheritdoc />
    public Task DeleteTokenAsync(string login, CancellationToken ct = default) => Task.CompletedTask;
}
