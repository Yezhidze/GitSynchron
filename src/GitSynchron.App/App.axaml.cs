using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Controls.Templates;
using GitSynchron.App.ViewModels;
using GitSynchron.App.Views;
using GitSynchron.Core;
using GitSynchron.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GitSynchron.App;

public partial class App : Application
{
    private static IHost? _host;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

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

    private static IHost CreateHost() =>
        Host.CreateDefaultBuilder()
            .ConfigureServices((context, services) =>
            {
                services.AddSingleton<MainViewModel>();
                services.AddSingleton<ViewLocator>();

                var connectionString = "Data Source=gitsynchron.db";
                var token = context.Configuration["GitHub:Token"];

                services.AddGitSynchronCore(token);
                services.AddGitSynchronInfrastructure(connectionString);
            })
            .Build();
}