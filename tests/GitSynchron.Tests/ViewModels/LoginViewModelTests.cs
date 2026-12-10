using GitSynchron.App.ViewModels;
using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Models.GitHub;
using GitSynchron.Core.Models.Journal;
using GitSynchron.Core.Services;
using GitSynchron.Tests.Fakes;

namespace GitSynchron.Tests.ViewModels;

/// <summary>Тесты экрана входа: кнопка, сообщение об ошибке и запись входа в журнал.</summary>
public sealed class LoginViewModelTests
{
    private readonly FakeGitHubService _gitHub = new();
    private readonly FakeLogRepository _log = new();

    private LoginViewModel CreateViewModel() => new(_gitHub, new JournalService(_log));

    [Fact]
    public void LoginButton_IsDisabled_WhileTokenIsEmpty()
    {
        var vm = CreateViewModel();

        Assert.False(vm.LoginCommand.CanExecute(null));
        vm.Token = "abc";
        Assert.True(vm.LoginCommand.CanExecute(null));
    }

    [Fact]
    public async Task SuccessfulLogin_RaisesLoggedIn_WithTrimmedToken()
    {
        var vm = CreateViewModel();
        vm.Token = "  abc  ";
        string? token = null;
        GitHubUser? user = null;
        vm.LoggedIn += (t, u) => { token = t; user = u; };

        await vm.LoginCommand.ExecuteAsync(null);

        Assert.Equal("abc", token);
        Assert.Equal("me", user!.Login);
        Assert.Null(vm.ErrorMessage);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task FailedLogin_ShowsRussianMessage_AndDoesNotGoFurther()
    {
        _gitHub.LoginError = new GitHubApiException("Токен неверный", 401);
        var vm = CreateViewModel();
        vm.Token = "bad";
        bool loggedIn = false;
        vm.LoggedIn += (_, _) => loggedIn = true;

        await vm.LoginCommand.ExecuteAsync(null);

        Assert.False(loggedIn);
        Assert.Equal("Токен неверный", vm.ErrorMessage);
    }

    [Fact]
    public async Task Login_IsWrittenToJournal_SuccessAndError()
    {
        var ok = CreateViewModel();
        ok.Token = "abc";
        await ok.LoginCommand.ExecuteAsync(null);

        _gitHub.LoginError = new GitHubApiException("Токен неверный", 401);
        var bad = CreateViewModel();
        bad.Token = "x";
        await bad.LoginCommand.ExecuteAsync(null);

        Assert.Equal(2, _log.Entries.Count);
        Assert.Equal(LogAction.Login, _log.Entries[0].Action);
        Assert.Equal(LogResult.Success, _log.Entries[0].Result);
        Assert.Equal("me", _log.Entries[0].Account);
        Assert.Equal(LogResult.Error, _log.Entries[1].Result);
        Assert.Equal(JournalService.UnknownAccount, _log.Entries[1].Account);
        Assert.Equal("Токен неверный", _log.Entries[1].ErrorMessage);
    }
}
