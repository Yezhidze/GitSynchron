using Avalonia.Controls;
using Avalonia.Controls.Templates;
using GitSynchron.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace GitSynchron.App;

/// <summary>Сопоставляет view-модель с представлением по имени с соглашением о суффиксе "View".</summary>
public sealed class ViewLocator : IDataTemplate
{
    private readonly IServiceProvider _services;

    public ViewLocator(IServiceProvider services)
    {
        _services = services;
    }

    public Control? Build(object? data)
    {
        if (data is null)
        {
            return null;
        }

        var viewModelType = data.GetType();
        var viewTypeName = viewModelType.FullName!.Replace("ViewModel", "View");
        var viewType = typeof(ViewLocator).Assembly.GetType(viewTypeName);

        if (viewType is null)
        {
            return null;
        }

        return (Control)Activator.CreateInstance(viewType)!;
    }

    public bool Match(object? data) => data is ViewModelBase;
}