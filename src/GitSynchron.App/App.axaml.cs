using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Controls.Templates;
using GitSynchron.App.Services;
using GitSynchron.App.ViewModels;
using GitSynchron.App.Views;
using GitSynchron.Core;
using GitSynchron.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GitSynchron.App;

/// <summary>
/// Приложение Avalonia. При запуске собирает DI-контейнер (все сервисы и view-модели),
/// подключает <see cref="ViewLocator"/> и открывает главное окно.
/// </summary>
public partial class App : Application
{
    private static IHost? _host;

    /// <summary>Загружает разметку приложения из <c>App.axaml</c> (стили, тема, ресурсы).</summary>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <summary>
    /// Вызывается, когда Avalonia готова: создаёт DI-контейнер, главное окно с <see cref="MainViewModel"/>
    /// и закрывает контейнер при выходе из программы.
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _host = CreateHost();
            DataTemplates.Add(_host.Services.GetRequiredService<ViewLocator>());

            desktop.MainWindow = new MainWindow
            {
                DataContext = _host.Services.GetRequiredService<MainViewModel>(),
            };

            desktop.Exit += (_, _) => _host?.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Регистрирует сервисы: экраны, окно выбора файла, GitHub (Core) и журнал (Infrastructure).</summary>
    private static IHost CreateHost() =>
        Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddSingleton<MainViewModel>();
                services.AddSingleton<ViewLocator>();
                services.AddSingleton<IFileDialogService, FileDialogService>();

                services.AddGitSynchronCore();
                services.AddGitSynchronInfrastructure();
            })
            .Build();
}