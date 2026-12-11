namespace GitSynchron.Infrastructure.Secrets;

/// <summary>Результат запуска внешней программы.</summary>
/// <param name="ExitCode">Код завершения (0 — успех).</param>
/// <param name="StandardOutput">Что программа вывела в stdout.</param>
public sealed record CommandResult(int ExitCode, string StandardOutput);

/// <summary>
/// Запуск внешней программы (<c>security</c> на macOS, <c>secret-tool</c> на Linux).
/// Вынесен в интерфейс, чтобы хранилища токенов можно было проверить в тестах без настоящих программ.
/// </summary>
public interface ICommandRunner
{
    /// <summary>Запускает программу и ждёт её завершения.</summary>
    /// <param name="fileName">Имя или путь программы.</param>
    /// <param name="arguments">Аргументы; каждый передаётся отдельно, без командной оболочки.</param>
    /// <param name="standardInput">Текст для stdin; <c>null</c>, если ничего передавать не нужно.</param>
    /// <param name="ct">Токен отмены операции.</param>
    Task<CommandResult> RunAsync(string fileName, IReadOnlyList<string> arguments, string? standardInput = null,
        CancellationToken ct = default);
}
