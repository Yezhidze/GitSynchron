using GitSynchron.Core.Models.Accounts;
using GitSynchron.Infrastructure.Accounts;

namespace GitSynchron.Tests.Accounts;

/// <summary>
/// Тесты <see cref="JsonSavedAccountsRepository"/> на настоящем файле во временной папке.
/// После каждого теста папка удаляется (<see cref="IDisposable"/>: xUnit вызывает Dispose сам).
/// </summary>
public sealed class JsonSavedAccountsRepositoryTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "GitSynchronTests", Guid.NewGuid().ToString("N"));
    private readonly string _path;
    private readonly JsonSavedAccountsRepository _repository;

    public JsonSavedAccountsRepositoryTests()
    {
        _path = Path.Combine(_folder, "sub", "accounts.json");
        _repository = new JsonSavedAccountsRepository(_path);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static SavedAccount Account(string login, int day = 1) => new()
    {
        Login = login,
        TokenType = TokenType.Classic,
        TokenTail = "a1b2",
        ExpiresAt = new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero),
        Scopes = new[] { "repo", "delete_repo" },
        LastLoginAt = new DateTimeOffset(2026, 12, day, 10, 0, 0, TimeSpan.Zero),
    };

    [Fact]
    public async Task MissingFile_GivesEmptyList()
    {
        Assert.Empty(await _repository.GetAllAsync());
        Assert.False(File.Exists(_path));
    }

    [Fact]
    public async Task SaveThenRead_KeepsAllFields_AndCreatesFolder()
    {
        SavedAccount account = Account("Yezhidze");

        await _repository.SaveAsync(account);
        var read = Assert.Single(await new JsonSavedAccountsRepository(_path).GetAllAsync());

        Assert.Equal(account.Login, read.Login);
        Assert.Equal(TokenType.Classic, read.TokenType);
        Assert.Equal("a1b2", read.TokenTail);
        Assert.Equal(account.ExpiresAt, read.ExpiresAt);
        Assert.Equal(new[] { "repo", "delete_repo" }, read.Scopes);
        Assert.Equal(account.LastLoginAt, read.LastLoginAt);
    }

    [Fact]
    public async Task Save_SameLoginInOtherCase_ReplacesEntry()
    {
        await _repository.SaveAsync(Account("Yezhidze", day: 1));
        await _repository.SaveAsync(Account("yezhidze", day: 5) with { TokenTail = "9999" });

        var read = Assert.Single(await _repository.GetAllAsync());
        Assert.Equal("yezhidze", read.Login);
        Assert.Equal("9999", read.TokenTail);
    }

    [Fact]
    public async Task List_IsSortedByLastLogin_NewestFirst()
    {
        await _repository.SaveAsync(Account("old", day: 1));
        await _repository.SaveAsync(Account("new", day: 9));
        await _repository.SaveAsync(Account("mid", day: 5));

        var logins = (await _repository.GetAllAsync()).Select(a => a.Login);

        Assert.Equal(new[] { "new", "mid", "old" }, logins);
    }

    [Fact]
    public async Task Remove_IgnoresCase_AndKeepsOthers()
    {
        await _repository.SaveAsync(Account("Yezhidze"));
        await _repository.SaveAsync(Account("Agira"));

        await _repository.RemoveAsync("YEZHIDZE");

        var read = Assert.Single(await _repository.GetAllAsync());
        Assert.Equal("Agira", read.Login);
    }

    [Fact]
    public async Task Remove_UnknownLogin_DoesNothing()
    {
        await _repository.SaveAsync(Account("Yezhidze"));

        await _repository.RemoveAsync("nobody");

        Assert.Single(await _repository.GetAllAsync());
    }

    [Fact]
    public async Task CorruptFile_GivesEmptyList_AndNextSaveRepairsIt()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        await File.WriteAllTextAsync(_path, "{ это не JSON");

        Assert.Empty(await _repository.GetAllAsync());

        await _repository.SaveAsync(Account("Yezhidze"));
        Assert.Single(await _repository.GetAllAsync());
    }

    [Fact]
    public async Task File_HasNoTokenAndNoComputedProperties_AndNoTempFileLeft()
    {
        SavedAccount account = SavedAccount.FromLogin(
            new Core.Models.GitHub.GitHubUser { Login = "me" }, "ghp_SECRETSECRETSECRETa1b2", DateTimeOffset.UnixEpoch);

        await _repository.SaveAsync(account);
        string json = await File.ReadAllTextAsync(_path);

        Assert.DoesNotContain("SECRET", json);
        Assert.DoesNotContain("DisplayText", json);
        Assert.False(File.Exists(_path + ".tmp"));
    }

    [Fact]
    public async Task ParallelSaves_AreNotLost()
    {
        // Без SemaphoreSlim часть записей затёрлась бы: каждый SaveAsync читает, меняет и пишет весь файл.
        IEnumerable<Task> saves = Enumerable.Range(1, 20).Select(i => _repository.SaveAsync(Account("user" + i)));

        await Task.WhenAll(saves);

        Assert.Equal(20, (await _repository.GetAllAsync()).Count);
    }

    [Fact]
    public async Task OldFile_WithRemovedAvatarUrl_StillLoads()
    {
        // Файл, записанный прежней версией программы, содержит поле AvatarUrl.
        // System.Text.Json по умолчанию пропускает незнакомые поля, поэтому такой файл читается без ошибки,
        // а при следующем сохранении лишнее поле из него исчезает.
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        await File.WriteAllTextAsync(_path, """
            [
              {
                "Login": "Yezhidze",
                "AvatarUrl": "https://avatars.githubusercontent.com/u/1",
                "TokenType": "Classic",
                "TokenTail": "a1b2",
                "ExpiresAt": null,
                "Scopes": ["repo"],
                "LastLoginAt": "2026-12-01T10:00:00+00:00"
              }
            ]
            """);

        var read = Assert.Single(await _repository.GetAllAsync());
        Assert.Equal("Yezhidze", read.Login);
        Assert.Equal("a1b2", read.TokenTail);

        await _repository.SaveAsync(read);
        Assert.DoesNotContain("AvatarUrl", await File.ReadAllTextAsync(_path));
    }
    [Fact]
    public void DefaultPath_IsInAppDataGitSynchronFolder()
    {
        string path = JsonSavedAccountsRepository.GetDefaultPath();

        Assert.EndsWith(Path.Combine("GitSynchron", "accounts.json"), path);
        Assert.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), path);
    }
}
