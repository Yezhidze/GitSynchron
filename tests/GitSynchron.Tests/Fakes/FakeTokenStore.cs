using GitSynchron.Core.Abstractions.Accounts;

namespace GitSynchron.Tests.Fakes;

/// <summary>
/// Поддельное хранилище токенов: словарь в памяти. Настоящий Credential Manager или Keychain
/// в тестах не трогаем, чтобы тесты не зависели от системы и не оставляли мусор.
/// </summary>
public sealed class FakeTokenStore : ITokenStore
{
    /// <summary>Сохранённые токены по логину (без учёта регистра).</summary>
    public Dictionary<string, string> Tokens { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public bool IsSupported { get; set; } = true;

    /// <summary>Если задано, любое обращение к хранилищу бросает эту ошибку.</summary>
    public Exception? Error { get; set; }

    /// <inheritdoc />
    public Task SaveTokenAsync(string login, string token, CancellationToken ct = default)
    {
        ThrowIfNeeded();
        Tokens[login] = token;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<string?> GetTokenAsync(string login, CancellationToken ct = default)
    {
        ThrowIfNeeded();
        return Task.FromResult(Tokens.TryGetValue(login, out string? token) ? token : null);
    }

    /// <inheritdoc />
    public Task DeleteTokenAsync(string login, CancellationToken ct = default)
    {
        ThrowIfNeeded();
        Tokens.Remove(login);
        return Task.CompletedTask;
    }

    private void ThrowIfNeeded()
    {
        if (Error != null)
        {
            throw Error;
        }
    }
}
