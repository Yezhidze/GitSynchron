using GitSynchron.Core.Abstractions.Accounts;

namespace GitSynchron.Infrastructure.Secrets;

/// <summary>
/// Хранит токены в libsecret (GNOME Keyring, KWallet и т. п.) через программу <c>secret-tool</c>.
/// Запись ищется по двум атрибутам: <c>service=GitSynchron</c> и <c>account=логин</c>.
/// </summary>
public sealed class LinuxSecretToolTokenStore : ITokenStore
{
    /// <summary>Имя программы.</summary>
    public const string ToolName = "secret-tool";

    /// <summary>Значение атрибута <c>service</c>.</summary>
    public const string ServiceName = "GitSynchron";

    private readonly ICommandRunner _runner;
    private readonly string? _toolPath;

    /// <summary>Создаёт хранилище.</summary>
    /// <param name="runner">Запуск программ (в тестах — подделка).</param>
    /// <param name="toolPath">Полный путь к <c>secret-tool</c>; <c>null</c>, если программа не установлена.</param>
    public LinuxSecretToolTokenStore(ICommandRunner runner, string? toolPath)
    {
        _runner = runner;
        _toolPath = toolPath;
    }

    /// <summary>Хранилище работает, только если <c>secret-tool</c> установлен (пакет <c>libsecret-tools</c>).</summary>
    public bool IsSupported => _toolPath != null;

    /// <inheritdoc />
    public async Task SaveTokenAsync(string login, string token, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        // Токен идёт через stdin, а не аргументом: аргументы любой процесс пользователя
        // видит в /proc/<pid>/cmdline и в выводе ps, а stdin — нет.
        CommandResult result = await _runner.RunAsync(Tool(),
            ["store", "--label", $"GitSynchron ({login.Trim()})", "service", ServiceName, "account", Key(login)],
            token.Trim(), ct);

        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"Не удалось сохранить токен в libsecret (код {result.ExitCode}).");
        }
    }

    /// <inheritdoc />
    public async Task<string?> GetTokenAsync(string login, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);

        CommandResult result = await _runner.RunAsync(Tool(),
            ["lookup", "service", ServiceName, "account", Key(login)], null, ct);

        // secret-tool lookup возвращает 1, если записи нет.
        if (result.ExitCode != 0)
        {
            return null;
        }

        string token = result.StandardOutput.Trim();
        return token.Length == 0 ? null : token;
    }

    /// <inheritdoc />
    public async Task DeleteTokenAsync(string login, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);

        // Код выхода не проверяем: «нечего удалять» для нас не ошибка.
        await _runner.RunAsync(Tool(), ["clear", "service", ServiceName, "account", Key(login)], null, ct);
    }

    private string Tool() =>
        _toolPath ?? throw new PlatformNotSupportedException("Программа secret-tool не установлена.");

    /// <summary>Логины не различают регистр, поэтому ключ — логин строчными буквами.</summary>
    private static string Key(string login) => login.Trim().ToLowerInvariant();
}
