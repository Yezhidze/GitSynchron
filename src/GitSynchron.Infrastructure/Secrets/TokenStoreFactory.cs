using GitSynchron.Core.Abstractions.Accounts;

namespace GitSynchron.Infrastructure.Secrets;

/// <summary>Операционная система с точки зрения хранилища токенов.</summary>
public enum SecretStorePlatform
{
    /// <summary>Система без поддерживаемого хранилища.</summary>
    Other = 0,

    /// <summary>Windows: Credential Manager.</summary>
    Windows,

    /// <summary>macOS: Keychain.</summary>
    MacOS,

    /// <summary>Linux: libsecret.</summary>
    Linux,
}

/// <summary>Выбирает реализацию <see cref="ITokenStore"/> под текущую операционную систему.</summary>
public static class TokenStoreFactory
{
    /// <summary>Определяет текущую систему через <see cref="OperatingSystem"/>.</summary>
    public static SecretStorePlatform DetectPlatform()
    {
        if (OperatingSystem.IsWindows())
        {
            return SecretStorePlatform.Windows;
        }

        if (OperatingSystem.IsMacOS())
        {
            return SecretStorePlatform.MacOS;
        }

        if (OperatingSystem.IsLinux())
        {
            return SecretStorePlatform.Linux;
        }

        return SecretStorePlatform.Other;
    }

    /// <summary>Создаёт хранилище для текущей системы.</summary>
    public static ITokenStore Create() => Create(DetectPlatform(), new CommandRunner());

    /// <summary>
    /// Создаёт хранилище для указанной системы. Отдельный метод с параметрами нужен для тестов:
    /// так можно проверить выбор для любой системы, не запуская тесты на ней.
    /// </summary>
    /// <param name="platform">Система.</param>
    /// <param name="runner">Запуск внешних программ для macOS и Linux.</param>
    /// <param name="linuxToolPath">
    /// Путь к <c>secret-tool</c>. Если не задан, программа ищется в <c>PATH</c>.
    /// </param>
    public static ITokenStore Create(SecretStorePlatform platform, ICommandRunner runner, string? linuxToolPath = null)
    {
        ArgumentNullException.ThrowIfNull(runner);

        return platform switch
        {
            // Проверка OperatingSystem.IsWindows() здесь нужна и анализатору платформ:
            // без неё он предупредит, что Windows-класс может создаться на другой системе.
            SecretStorePlatform.Windows when OperatingSystem.IsWindows() => new WindowsCredentialTokenStore(),
            SecretStorePlatform.MacOS => new MacKeychainTokenStore(runner),
            SecretStorePlatform.Linux => new LinuxSecretToolTokenStore(
                runner, linuxToolPath ?? CommandRunner.FindOnPath(LinuxSecretToolTokenStore.ToolName)),
            _ => new UnsupportedTokenStore(),
        };
    }
}
