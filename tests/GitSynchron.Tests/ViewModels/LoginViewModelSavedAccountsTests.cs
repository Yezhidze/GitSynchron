using GitSynchron.App.ViewModels;
using GitSynchron.Core.Exceptions;
using GitSynchron.Core.Models.Accounts;
using GitSynchron.Core.Services;
using GitSynchron.Tests.Fakes;

namespace GitSynchron.Tests.ViewModels;

/// <summary>
/// Тесты сохранённых аккаунтов на экране входа: выпадающий список, «Запомнить токен»,
/// «Удалить из списка», удаление после 401 и предупреждение о сроке.
/// </summary>
public sealed class LoginViewModelSavedAccountsTests
{
    private const string SavedToken = "ghp_savedsavedsaved1111";

    private static readonly DateTimeOffset Now = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeGitHubService _gitHub = new();
    private readonly FakeLogRepository _log = new();
    private readonly FakeSavedAccountsRepository _accounts = new();
    private readonly FakeTokenStore _tokens = new();
    private readonly FakeTimeProvider _time = new(Now);

    private LoginViewModel CreateViewModel() => new(_gitHub, new JournalService(_log), _accounts, _tokens, _time);

    /// <summary>Кладёт в хранилища аккаунт «me» с токеном и возвращает его.</summary>
    private SavedAccount AddSaved(DateTimeOffset? expires = null)
    {
        var account = new SavedAccount
        {
            Login = "me",
            TokenType = TokenType.Classic,
            TokenTail = "1111",
            ExpiresAt = expires,
            LastLoginAt = Now.AddDays(-10),
        };
        _accounts.Accounts.Add(account);
        _tokens.Tokens["me"] = SavedToken;
        return account;
    }

    private async Task<LoginViewModel> CreateLoadedAsync()
    {
        var vm = CreateViewModel();
        await vm.LoadSavedAccountsCommand.ExecuteAsync(null);
        return vm;
    }

    [Fact]
    public async Task WithoutStores_ScreenWorksAsBefore()
    {
        var vm = new LoginViewModel(_gitHub, new JournalService(_log));
        await vm.LoadSavedAccountsCommand.ExecuteAsync(null);
        vm.Token = "abc";
        bool loggedIn = false;
        vm.LoggedIn += (_, _) => loggedIn = true;

        await vm.LoginCommand.ExecuteAsync(null);

        Assert.False(vm.CanRemember);
        Assert.False(vm.HasSavedAccounts);
        Assert.True(loggedIn);
    }

    [Fact]
    public void UnsupportedStore_HidesRememberCheckbox()
    {
        _tokens.IsSupported = false;

        Assert.False(CreateViewModel().CanRemember);
    }

    [Fact]
    public async Task Load_FillsDropdown()
    {
        AddSaved();

        var vm = await CreateLoadedAsync();

        Assert.True(vm.HasSavedAccounts);
        Assert.Equal("me · ghp_…1111 · бессрочный", Assert.Single(vm.SavedAccounts).DisplayText);
    }

    [Fact]
    public async Task SelectingAccount_FillsTokenFromStore_AndTicksRemember()
    {
        AddSaved();
        var vm = await CreateLoadedAsync();

        vm.SelectedAccount = vm.SavedAccounts[0];
        await TestHelpers.WaitUntilAsync(() => vm.Token.Length > 0);

        Assert.Equal(SavedToken, vm.Token);
        Assert.True(vm.RememberToken);
        Assert.Null(vm.ExpiryWarning);
        Assert.True(vm.LoginCommand.CanExecute(null));
    }

    [Fact]
    public async Task SelectingAccount_WithoutTokenInStore_ShowsError()
    {
        AddSaved();
        _tokens.Tokens.Clear();
        var vm = await CreateLoadedAsync();

        vm.SelectedAccount = vm.SavedAccounts[0];
        await TestHelpers.WaitUntilAsync(() => vm.ErrorMessage != null);

        Assert.Equal(string.Empty, vm.Token);
        Assert.Contains("не найден", vm.ErrorMessage);
    }

    [Fact]
    public async Task SelectingAccount_ExpiringSoon_ShowsWarning()
    {
        AddSaved(expires: Now.AddDays(2));
        var vm = await CreateLoadedAsync();

        vm.SelectedAccount = vm.SavedAccounts[0];
        await TestHelpers.WaitUntilAsync(() => vm.ExpiryWarning != null);

        Assert.Contains("осталось дней: 2", vm.ExpiryWarning);
    }

    [Fact]
    public async Task SelectingAccount_Expired_ShowsWarning()
    {
        AddSaved(expires: Now.AddDays(-1));
        var vm = await CreateLoadedAsync();

        vm.SelectedAccount = vm.SavedAccounts[0];
        await TestHelpers.WaitUntilAsync(() => vm.ExpiryWarning != null);

        Assert.Contains("истёк", vm.ExpiryWarning);
    }

    [Fact]
    public async Task Login_WithRemember_SavesTokenToStore_AndOnlyMaskToFile()
    {
        var vm = await CreateLoadedAsync();
        vm.Token = " ghp_newnewnewnew2222 ";
        vm.RememberToken = true;

        await vm.LoginCommand.ExecuteAsync(null);

        Assert.Equal("ghp_newnewnewnew2222", _tokens.Tokens["me"]);
        var saved = Assert.Single(_accounts.Accounts);
        Assert.Equal("me", saved.Login);
        Assert.Equal("2222", saved.TokenTail);
        Assert.Equal(Now, saved.LastLoginAt);
    }

    [Fact]
    public async Task Login_WithoutRemember_SavesNothing()
    {
        var vm = await CreateLoadedAsync();
        vm.Token = "ghp_newnewnewnew2222";

        await vm.LoginCommand.ExecuteAsync(null);

        Assert.Empty(_tokens.Tokens);
        Assert.Empty(_accounts.Accounts);
    }

    [Fact]
    public async Task Login_WithSavedAccount_UpdatesLastLogin()
    {
        AddSaved();
        var vm = await CreateLoadedAsync();
        vm.SelectedAccount = vm.SavedAccounts[0];
        await TestHelpers.WaitUntilAsync(() => vm.Token.Length > 0);

        await vm.LoginCommand.ExecuteAsync(null);

        Assert.Equal(Now, Assert.Single(_accounts.Accounts).LastLoginAt);
    }

    [Fact]
    public async Task Login_WhenStoreFails_StillLogsIn()
    {
        var vm = await CreateLoadedAsync();
        vm.Token = "ghp_newnewnewnew2222";
        vm.RememberToken = true;
        _tokens.Error = new InvalidOperationException("хранилище заблокировано");
        bool loggedIn = false;
        vm.LoggedIn += (_, _) => loggedIn = true;

        await vm.LoginCommand.ExecuteAsync(null);

        Assert.True(loggedIn);
        Assert.Empty(_accounts.Accounts);
        Assert.Null(vm.ErrorMessage);
        Assert.Equal("Вход выполнен, но токен не удалось запомнить: хранилище заблокировано", vm.InfoMessage);
    }

    [Fact]
    public async Task RemoveButton_DeletesMetadataAndToken_AndClearsField()
    {
        AddSaved();
        var vm = await CreateLoadedAsync();
        Assert.False(vm.RemoveSelectedCommand.CanExecute(null)); // ничего не выбрано
        vm.SelectedAccount = vm.SavedAccounts[0];
        await TestHelpers.WaitUntilAsync(() => vm.Token.Length > 0);

        await vm.RemoveSelectedCommand.ExecuteAsync(null);

        Assert.Empty(_accounts.Accounts);
        Assert.Empty(_tokens.Tokens);
        Assert.Empty(vm.SavedAccounts);
        Assert.False(vm.HasSavedAccounts);
        Assert.Equal(string.Empty, vm.Token);
        Assert.Contains("удалён", vm.InfoMessage);
    }

    [Fact]
    public async Task Status401_OnSavedToken_RemovesAccount_AndTellsUser()
    {
        AddSaved();
        _gitHub.LoginError = new GitHubApiException("Токен неверный", 401);
        var vm = await CreateLoadedAsync();
        vm.SelectedAccount = vm.SavedAccounts[0];
        await TestHelpers.WaitUntilAsync(() => vm.Token.Length > 0);

        await vm.LoginCommand.ExecuteAsync(null);

        Assert.Empty(_accounts.Accounts);
        Assert.Empty(_tokens.Tokens);
        Assert.Empty(vm.SavedAccounts);
        Assert.Equal("Токен неверный", vm.ErrorMessage);
        Assert.Contains("больше не действует", vm.InfoMessage);
    }

    [Fact]
    public async Task Status401_OnManuallyTypedToken_DoesNotRemoveSavedAccount()
    {
        AddSaved();
        _gitHub.LoginError = new GitHubApiException("Токен неверный", 401);
        var vm = await CreateLoadedAsync();
        vm.SelectedAccount = vm.SavedAccounts[0];
        await TestHelpers.WaitUntilAsync(() => vm.Token.Length > 0);
        vm.Token = "ghp_typedbyhand3333"; // пользователь стёр подставленный токен и вписал другой

        await vm.LoginCommand.ExecuteAsync(null);

        Assert.Single(_accounts.Accounts);
        Assert.True(_tokens.Tokens.ContainsKey("me"));
    }

    [Fact]
    public async Task Status403_OnSavedToken_KeepsAccount()
    {
        AddSaved();
        _gitHub.LoginError = new GitHubApiException("Нет прав", 403);
        var vm = await CreateLoadedAsync();
        vm.SelectedAccount = vm.SavedAccounts[0];
        await TestHelpers.WaitUntilAsync(() => vm.Token.Length > 0);

        await vm.LoginCommand.ExecuteAsync(null);

        Assert.Single(_accounts.Accounts);
    }

    [Fact]
    public async Task MainViewModel_PassesStores_ToLoginScreen()
    {
        AddSaved();
        var main = new MainViewModel(_gitHub, new JournalService(_log), _log, new FakeFileDialogService(), _accounts, _tokens);

        var login = Assert.IsType<LoginViewModel>(main.CurrentViewModel);
        await TestHelpers.WaitUntilAsync(() => login.HasSavedAccounts);

        Assert.True(login.CanRemember);
    }
}
