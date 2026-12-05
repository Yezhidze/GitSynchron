using Microsoft.Extensions.DependencyInjection;

namespace GitSynchron.App.ViewModels;

public sealed class ViewModelLocator
{
    private readonly IServiceProvider _services;

    public ViewModelLocator(IServiceProvider services)
    {
        _services = services;
    }

    public MainViewModel Main => _services.GetRequiredService<MainViewModel>();
}