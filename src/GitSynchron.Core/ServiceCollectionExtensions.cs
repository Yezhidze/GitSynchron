using GitSynchron.Core.Abstractions.GitHub;
using GitSynchron.Core.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GitSynchron.Core;

/// <summary>Расширения для регистрации сервисов ядра в DI-контейнере.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Регистрирует сервисы GitSynchron.Core.</summary>
    /// <param name="services">Коллекция сервисов.</param>
    /// <returns>Та же коллекция сервисов, чтобы можно было вызывать методы цепочкой.</returns>
    public static IServiceCollection AddGitSynchronCore(this IServiceCollection services)
    {
        // AddHttpClient сам создаёт и правильно переиспользует HttpClient для GitHubService.
        // Токен передаётся в каждый запрос, поэтому здесь его нет.
        services.AddHttpClient<IGitHubService, GitHubService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
        });

        // Запись в журнал из программы (ILogRepository регистрирует проект Infrastructure).
        services.AddSingleton<JournalService>();

        return services;
    }
}
