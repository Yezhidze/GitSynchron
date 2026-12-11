using GitSynchron.Infrastructure.Secrets;
using GitSynchron.Tests.Fakes;

namespace GitSynchron.Tests.Accounts;

/// <summary>
/// Тесты хранилищ токенов. macOS и Linux проверяются с поддельным запуском программ
/// (<see cref="FakeCommandRunner"/>): смотрим, какие команды ушли и куда попал токен.
/// Настоящее хранилище трогает только один тест — и только на Windows вне CI.
/// </summary>
public sealed class TokenStoreTests
{
    private readonly FakeCommandRunner _runner = new();

    [Fact]
    public void Factory_UnknownSystem_GivesUnsupportedStore()
    {
        var store = TokenStoreFactory.Create(SecretStorePlatform.Other, _runner);

        Assert.IsType<UnsupportedTokenStore>(store);
        Assert.False(store.IsSupported);
    }

    [Fact]
    public void Factory_Linux_WithoutSecretTool_IsNotSupported()
    {
        var store = TokenStoreFactory.Create(SecretStorePlatform.Linux, _runner, linuxToolPath: null);

        // На машине разработчика secret-tool в PATH обычно нет; если вдруг есть, проверяем тип.
        Assert.IsType<LinuxSecretToolTokenStore>(store);
        Assert.Equal(CommandRunner.FindOnPath("secret-tool") != null, store.IsSupported);
    }

    [Fact]
    public void Factory_Linux_WithSecretTool_IsSupported()
    {
        var store = TokenStoreFactory.Create(SecretStorePlatform.Linux, _runner, "/usr/bin/secret-tool");

        Assert.True(store.IsSupported);
    }

    [Fact]
    public void Factory_MacOS_GivesKeychainStore()
    {
        Assert.IsType<MacKeychainTokenStore>(TokenStoreFactory.Create(SecretStorePlatform.MacOS, _runner));
    }

    [Fact]
    public void Factory_Windows_GivesCredentialManagerOnlyOnWindows()
    {
        var store = TokenStoreFactory.Create(SecretStorePlatform.Windows, _runner);

        if (OperatingSystem.IsWindows())
        {
            Assert.IsType<WindowsCredentialTokenStore>(store);
        }
        else
        {
            Assert.IsType<UnsupportedTokenStore>(store);
        }
    }

    [Fact]
    public void DetectPlatform_MatchesCurrentSystem()
    {
        SecretStorePlatform expected = OperatingSystem.IsWindows() ? SecretStorePlatform.Windows
            : OperatingSystem.IsMacOS() ? SecretStorePlatform.MacOS
            : OperatingSystem.IsLinux() ? SecretStorePlatform.Linux
            : SecretStorePlatform.Other;

        Assert.Equal(expected, TokenStoreFactory.DetectPlatform());
    }

    [Fact]
    public async Task UnsupportedStore_ReadsNothing_AndRefusesToSave()
    {
        var store = new UnsupportedTokenStore();

        Assert.Null(await store.GetTokenAsync("me"));
        await store.DeleteTokenAsync("me");
        await Assert.ThrowsAsync<PlatformNotSupportedException>(() => store.SaveTokenAsync("me", "t"));
    }

    [Fact]
    public async Task Linux_Save_PassesTokenThroughStdin_NotArguments()
    {
        var store = new LinuxSecretToolTokenStore(_runner, "/usr/bin/secret-tool");

        await store.SaveTokenAsync("Yezhidze", " ghp_secret1234 ");

        var call = Assert.Single(_runner.Calls);
        Assert.Equal("/usr/bin/secret-tool", call.FileName);
        Assert.Equal("ghp_secret1234", call.StandardInput);
        Assert.DoesNotContain(call.Arguments, a => a.Contains("secret1234"));
        Assert.Equal(new[] { "service", "GitSynchron", "account", "yezhidze" }, call.Arguments.Skip(3));
    }

    [Fact]
    public async Task Linux_Lookup_ReturnsTrimmedToken_OrNullWhenMissing()
    {
        var store = new LinuxSecretToolTokenStore(_runner, "/usr/bin/secret-tool");

        _runner.Result = new CommandResult(0, "ghp_abc\n");
        Assert.Equal("ghp_abc", await store.GetTokenAsync("me"));

        _runner.Result = new CommandResult(1, string.Empty);
        Assert.Null(await store.GetTokenAsync("me"));
    }

    [Fact]
    public async Task Linux_Delete_CallsClear()
    {
        var store = new LinuxSecretToolTokenStore(_runner, "/usr/bin/secret-tool");

        await store.DeleteTokenAsync("Me");

        Assert.Equal(new[] { "clear", "service", "GitSynchron", "account", "me" }, Assert.Single(_runner.Calls).Arguments);
    }

    [Fact]
    public async Task Mac_Save_UsesUpdateFlagAndServiceName()
    {
        var store = new MacKeychainTokenStore(_runner, "/usr/bin/security");

        await store.SaveTokenAsync("Yezhidze", "ghp_abc12345");

        var call = Assert.Single(_runner.Calls);
        Assert.Equal(
            new[] { "add-generic-password", "-U", "-s", "GitSynchron", "-a", "yezhidze", "-w", "ghp_abc12345" },
            call.Arguments);
        Assert.Null(call.StandardInput);
    }

    [Fact]
    public async Task Mac_Find_NotFoundCode44_GivesNull_AndOtherErrorThrows()
    {
        var store = new MacKeychainTokenStore(_runner, "/usr/bin/security");

        _runner.Result = new CommandResult(MacKeychainTokenStore.ItemNotFoundExitCode, string.Empty);
        Assert.Null(await store.GetTokenAsync("me"));
        await store.DeleteTokenAsync("me"); // «нечего удалять» — не ошибка

        _runner.Result = new CommandResult(51, string.Empty);
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.GetTokenAsync("me"));
    }

    [Fact]
    public async Task Windows_RealCredentialManager_Roundtrip()
    {
        // Настоящий Credential Manager: только на Windows и не в CI (на GitHub Actions переменная CI задана).
        if (!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("CI") != null)
        {
            return;
        }

        var store = new WindowsCredentialTokenStore();
        string login = "gitsynchron-test-" + Guid.NewGuid().ToString("N");
        try
        {
            Assert.Null(await store.GetTokenAsync(login));

            await store.SaveTokenAsync(login, "ghp_test_not_a_real_token_1234");
            Assert.Equal("ghp_test_not_a_real_token_1234", await store.GetTokenAsync(login.ToUpperInvariant()));

            await store.SaveTokenAsync(login, "ghp_test_second_value_5678");
            Assert.Equal("ghp_test_second_value_5678", await store.GetTokenAsync(login));
        }
        finally
        {
            await store.DeleteTokenAsync(login);
        }

        Assert.Null(await store.GetTokenAsync(login));
        await store.DeleteTokenAsync(login); // повторное удаление — не ошибка
    }
}
