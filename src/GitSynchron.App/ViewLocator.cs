using Avalonia.Controls;
using Avalonia.Controls.Templates;
using GitSynchron.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace GitSynchron.App;

/// <summary>Сопоставляет view-модель с представлением по имени с соглашением о суффиксе "View".</summary>
public sealed class ViewLocator : IDataTemplate
{
    private readonly IServiceProvider _services;

    /// <summary>Создаёт локатор. Контейнер сервисов передаёт DI.</summary>
    /// <param name="services">Контейнер сервисов приложения.</param>
    public ViewLocator(IServiceProvider services)
    {
        _services = services;
    }

    /// <summary>
    /// Создаёт представление для view-модели: в полном имени типа «ViewModel» заменяется на «View»
    /// (например, <c>ViewModels.LoginViewModel</c> → <c>Views.LoginView</c>).
    /// </summary>
    /// <param name="data">View-модель, которую нужно показать.</param>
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
            // Для неизвестной view-модели показываем понятную заглушку, а не падаем.
            return new TextBlock { Text = "Нет представления для: " + viewModelType.Name };
        }

        return (Control)Activator.CreateInstance(viewType)!;
    }

    /// <summary>Локатор отвечает только за view-модели экранов (наследники <see cref="ViewModelBase"/>).</summary>
    /// <param name="data">Объект, для которого Avalonia ищет шаблон.</param>
    public bool Match(object? data) => data is ViewModelBase;
}