using GitSynchron.Core.Abstractions.Accounts;

namespace GitSynchron.Infrastructure.Secrets;

/// <summary>
/// Хранит токены в связке ключей macOS (Keychain) через встроенную программу <c>security</c>.
/// Запись: сервис <c>GitSynchron</c>, аккаунт — логин GitHub.
/// </summary>
/// <remarks>
/// <c>security add-generic-password</c> принимает пароль только аргументом <c>-w</c>, через stdin
/// он его без интерактивного режима не читает. Поэтому на время записи (доли секунды) токен
/// виден в списке процессов этого же пользователя. В журналы и на экран он не попадает:
/// <see cref="CommandRunner"/> ничего не печатает.
/// </remarks>
public sealed class MacKeychainTokenStore : ITokenStore
{
    /// <summary>Стандартный путь программы <c>security</c> на macOS.</summary>
    public const string DefaultSecurityPath = "/usr/bin/security";

    /// <summary>Имя сервиса в связке ключей.</summary>
    public const string ServiceName = "GitSynchron";

    /// <summary>Код выхода <c>security</c>, когда запись не найдена.</summary>
    public const int ItemNotFoundExitCode = 44;

    private readonly ICommandRunner _runner;
    private readonly string _securityPath;

    /// <summary>Создаёт хранилище.</summary>
    /// <param name="runner">Запуск программ (в тестах — подделка).</param>
    /// <param name="securityPath">Путь к <c>security</c>.</param>
    public MacKeychainTokenStore(ICommandRunner runner, string securityPath = DefaultSecurityPath)
    {
        _runner = runner;
        _securityPath = securityPath;
    }

    /// <inheritdoc />
    public bool IsSupported => File.Exists(_securityPath);

    /// <inheritdoc />
    public async Task SaveTokenAsync(string login, string token, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        // -U: если запись уже есть, обновить её, а не падать с ошибкой «уже существует».
        CommandResult result = await _runner.RunAsync(_securityPath,
            ["add-generic-password", "-U", "-s", ServiceName, "-a", Key(login), "-w", token.Trim()], null, ct);

        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"Не удалось сохранить токен в связке ключей (код {result.ExitCode}).");
        }
    }

    /// <inheritdoc />
    public async Task<string?> GetTokenAsync(string login, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);

        // -w: вывести только пароль, без остальных полей записи.
        CommandResult result = await _runner.RunAsync(_securityPath,
            ["find-generic-password", "-s", ServiceName, "-a", Key(login), "-w"], null, ct);

        if (result.ExitCode == ItemNotFoundExitCode)
        {
            return null;
        }

        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"Не удалось прочитать токен из связки ключей (код {result.ExitCode}).");
        }

        string token = result.StandardOutput.Trim();
        return token.Length == 0 ? null : token;
    }

    /// <inheritdoc />
    public async Task DeleteTokenAsync(string login, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);

        CommandResult result = await _runner.RunAsync(_securityPath,
            ["delete-generic-password", "-s", ServiceName, "-a", Key(login)], null, ct);

        if (result.ExitCode != 0 && result.ExitCode != ItemNotFoundExitCode)
        {
            throw new InvalidOperationException($"Не удалось удалить токен из связки ключей (код {result.ExitCode}).");
        }
    }

    /// <summary>Логины не различают регистр, поэтому ключ — логин строчными буквами.</summary>
    private static string Key(string login) => login.Trim().ToLowerInvariant();
}
