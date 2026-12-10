using GitSynchron.App.ViewModels;
using GitSynchron.Tests.Fakes;

namespace GitSynchron.Tests.ViewModels;

/// <summary>Тесты окна подтверждения удаления.</summary>
public sealed class ConfirmViewModelTests
{
    [Fact]
    public void CountsForks_AndRequiresCheckbox()
    {
        var vm = new ConfirmViewModel(new[] { FakeGitHubService.R("a", fork: true), FakeGitHubService.R("b") });

        Assert.Equal(2, vm.Count);
        Assert.Equal(1, vm.ForkCount);
        Assert.True(vm.HasForks);
        Assert.Contains("форки", vm.ForkWarning);
        Assert.False(vm.ConfirmCommand.CanExecute(null));   // без галочки «Я понимаю» удалить нельзя

        vm.IsConfirmed = true;
        Assert.True(vm.ConfirmCommand.CanExecute(null));
    }

    [Fact]
    public void NoForks_NoWarning()
    {
        var vm = new ConfirmViewModel(new[] { FakeGitHubService.R("a") });

        Assert.False(vm.HasForks);
        Assert.Equal(string.Empty, vm.ForkWarning);
    }
}
