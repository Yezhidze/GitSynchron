using GitSynchron.Core.Abstractions.Journal;
using GitSynchron.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace GitSynchron.Infrastructure;

/// <summary>Расширения для регистрации сервисов Infrastructure.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Регистрирует журнал (<see cref="ILogRepository"/>) и сразу создаёт базу данных, если её ещё нет.
    /// </summary>
    /// <param name="services">Коллекция сервисов.</param>
    /// <param name="databasePath">
    /// Путь к файлу базы. Если не указан, используется
    /// <see cref="LogDatabase.GetDefaultPath"/> (папка данных пользователя).
    /// </param>
    /// <returns>Та же коллекция сервисов, чтобы можно было вызывать методы цепочкой.</returns>
    public static IServiceCollection AddGitSynchronInfrastructure(
        this IServiceCollection services,
        string? databasePath = null)
    {
        string path = databasePath ?? LogDatabase.GetDefaultPath();

        // База создаётся при запуске приложения, а не при первой записи в журнал.
        LogDatabase.EnsureCreated(path);

        services.AddSingleton<ILogRepository>(
            new LogRepository(LogDatabase.BuildConnectionString(path)));

        return services;
    }
}
