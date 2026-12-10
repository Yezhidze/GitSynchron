using Dapper;
using GitSynchron.Core.Abstractions.Journal;
using GitSynchron.Infrastructure;
using GitSynchron.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using static GitSynchron.Tests.Journal.JournalTestData;

namespace GitSynchron.Tests.Journal;

/// <summary>
/// Тесты создания базы: файл в папке данных пользователя, таблица <c>Log</c>,
/// миграция старой базы без столбца <c>OperationId</c> и регистрация в DI.
/// </summary>
public sealed class LogDatabaseTests : IDisposable
{
    // Для проверок именно файла база создаётся во временной папке и удаляется после теста.
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "gs-db-" + Guid.NewGuid().ToString("N"));

    private string DbPath => Path.Combine(_folder, "sub", "gitsynchron.db");

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();   // иначе пул подключений держит файл и его нельзя удалить
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, true);
        }
    }

    [Fact]
    public void DefaultPath_IsInLocalAppData_NotNextToProgram()
    {
        string path = LogDatabase.GetDefaultPath();

        Assert.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), path);
        Assert.EndsWith(Path.Combine("GitSynchron", "gitsynchron.db"), path);
    }

    [Fact]
    public void EnsureCreated_CreatesFolderAndFile_AndCanBeCalledAgain()
    {
        Assert.False(File.Exists(DbPath));

        LogDatabase.EnsureCreated(DbPath);
        LogDatabase.EnsureCreated(DbPath);

        Assert.True(File.Exists(DbPath));
    }

    [Fact]
    public void NewDatabase_HasOperationIdColumn_AndIndex()
    {
        using var database = new InMemoryLogDatabase();

        var columns = database.Connection.Query<string>("SELECT name FROM pragma_table_info('Log')").ToList();
        var indexes = database.Connection.Query<string>("SELECT name FROM sqlite_master WHERE type = 'index'");

        Assert.Equal(new[] { "Id", "Timestamp", "Account", "Repository", "Action", "Result", "ErrorMessage", "OperationId" }, columns);
        Assert.Contains("IX_Log_OperationId", indexes);
    }

    [Fact]
    public async Task OldDatabase_GetsOperationIdColumn_AndKeepsOldRows()
    {
        using var database = new InMemoryLogDatabase(createSchema: false);
        // Таблица в том виде, в каком её создавала первая версия программы, — без OperationId.
        database.Connection.Execute(
            "CREATE TABLE Log (Id INTEGER PRIMARY KEY AUTOINCREMENT, Timestamp TEXT NOT NULL, Account TEXT NOT NULL, " +
            "Repository TEXT NULL, Action TEXT NOT NULL, Result TEXT NOT NULL, ErrorMessage TEXT NULL);");
        database.Connection.Execute(
            "INSERT INTO Log (Timestamp, Account, Repository, Action, Result, ErrorMessage) " +
            "VALUES ('2026-12-01T10:00:00.0000000Z', 'old', 'o/r', 'Delete', 'Success', NULL);");

        LogDatabase.CreateSchema(database.Connection);
        LogDatabase.CreateSchema(database.Connection);   // повторный запуск ничего не ломает

        var repository = database.CreateRepository();
        var old = Assert.Single(await repository.GetEntriesAsync());
        Assert.Equal("old", old.Account);
        Assert.Null(old.OperationId);

        var operation = Guid.NewGuid();
        await repository.AddEntryAsync(Entry(Local(12, 2), "me/new", operationId: operation));
        Assert.Equal("me/new", Assert.Single(await repository.GetOperationEntriesAsync(operation)).Repository);
    }

    [Fact]
    public async Task AddGitSynchronInfrastructure_CreatesDatabase_AndRegistersOneRepository()
    {
        var services = new ServiceCollection();

        services.AddGitSynchronInfrastructure(DbPath);
        Assert.True(File.Exists(DbPath));   // база создана сразу при регистрации

        using var provider = services.BuildServiceProvider();
        var repository = provider.GetRequiredService<ILogRepository>();
        Assert.Same(repository, provider.GetRequiredService<ILogRepository>());
        await repository.AddEntryAsync(Entry(DateTimeOffset.UtcNow));
        Assert.Single(await repository.GetEntriesAsync());
    }
}
