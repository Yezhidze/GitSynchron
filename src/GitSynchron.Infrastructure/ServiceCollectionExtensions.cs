using GitSynchron.Core.Abstractions.Accounts;
using GitSynchron.Core.Abstractions.Journal;
using GitSynchron.Infrastructure.Accounts;
using GitSynchron.Infrastructure.Persistence;
using GitSynchron.Infrastructure.Secrets;
using Microsoft.Extensions.DependencyInjection;

namespace GitSynchron.Infrastructure;

/// <summary>Расширения для регистрации сервисов Infrastructure.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Регистрирует журнал (<see cref="ILogRepository"/>) и сразу создаёт базу данных, если её ещё нет.
    /// Также регистрирует сохранённые аккаунты (<see cref="ISavedAccountsRepository"/>)
    /// и хранилище токенов (<see cref="ITokenStore"/>) для текущей системы.
    /// </summary>
    /// <param name="services">Коллекция сервисов.</param>
    /// <param name="databasePath">
    /// Путь к файлу базы. Если не указан, используется
    /// <see cref="LogDatabase.GetDefaultPath"/> (папка данных пользователя).
    /// </param>
    /// <param name="accountsPath">
    /// Путь к <c>accounts.json</c>. Если не указан, используется
    /// <see cref="JsonSavedAccountsRepository.GetDefaultPath"/>.
    /// </param>
    /// <returns>Та же коллекция сервисов, чтобы можно было вызывать методы цепочкой.</returns>
    public static IServiceCollection AddGitSynchronInfrastructure(
        this IServiceCollection services,
        string? databasePath = null,
        string? accountsPath = null)
    {
        string path = databasePath ?? LogDatabase.GetDefaultPath();

        // База создаётся при запуске приложения, а не при первой записи в журнал.
        LogDatabase.EnsureCreated(path);

        services.AddSingleton<ILogRepository>(
            new LogRepository(LogDatabase.BuildConnectionString(path)));

        // Singleton: один объект на всю программу, значит, и один SemaphoreSlim на файл.
        services.AddSingleton<ISavedAccountsRepository>(
            new JsonSavedAccountsRepository(accountsPath ?? JsonSavedAccountsRepository.GetDefaultPath()));

        // Фабрика сама выбирает Credential Manager, Keychain, libsecret или «не поддерживается».
        services.AddSingleton<ITokenStore>(_ => TokenStoreFactory.Create());

        return services;
    }
}
