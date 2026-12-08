using GitSynchron.Core.Abstractions.Data;
using GitSynchron.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace GitSynchron.Infrastructure;

/// <summary>Расширения для регистрации сервисов Infrastructure.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Регистрирует SQLite-персистентность (Dapper).</summary>
    /// <param name="services">Коллекция сервисов.</param>
    /// <param name="connectionString">Строка подключения SQLite.</param>
    public static IServiceCollection AddGitSynchronInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddSingleton<ISyncItemRepository>(new SyncItemRepository(connectionString));
        return services;
    }
}