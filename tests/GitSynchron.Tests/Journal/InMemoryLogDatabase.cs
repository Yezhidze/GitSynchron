using GitSynchron.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;

namespace GitSynchron.Tests.Journal;

/// <summary>
/// База журнала SQLite целиком в оперативной памяти — для быстрых тестов без файлов на диске.
/// <para>
/// Почему не просто <c>Data Source=:memory:</c>: такая база живёт, только пока открыто одно-единственное
/// подключение, и видна только ему. А <see cref="LogRepository"/> на каждую операцию открывает своё новое
/// подключение — оно увидело бы пустую базу без таблицы.
/// </para>
/// <para>
/// Поэтому база получает уникальное имя и режим <c>Mode=Memory;Cache=Shared</c>: все подключения
/// с этой строкой видят одну и ту же базу в памяти. Чтобы база не исчезла между операциями,
/// класс держит одно «сторожевое» подключение открытым, пока идёт тест, и закрывает его в <see cref="Dispose"/>.
/// </para>
/// </summary>
public sealed class InMemoryLogDatabase : IDisposable
{
    private readonly SqliteConnection _keeper;

    /// <summary>Создаёт пустую базу в памяти с таблицей <c>Log</c>.</summary>
    /// <param name="createSchema">
    /// <c>false</c> — не создавать таблицу (чтобы тест сам создал таблицу старой версии и проверил миграцию).
    /// </param>
    public InMemoryLogDatabase(bool createSchema = true)
    {
        // Уникальное имя: каждый тест получает свою отдельную базу.
        ConnectionString = $"Data Source=GitSynchronTests_{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        _keeper = new SqliteConnection(ConnectionString);
        _keeper.Open();

        if (createSchema)
        {
            LogDatabase.CreateSchema(_keeper);
        }
    }

    /// <summary>Строка подключения к этой базе.</summary>
    public string ConnectionString { get; }

    /// <summary>Открытое подключение — для проверочных SQL-запросов в тестах.</summary>
    public SqliteConnection Connection => _keeper;

    /// <summary>Настоящий <see cref="LogRepository"/>, работающий с этой базой.</summary>
    public LogRepository CreateRepository() => new(ConnectionString);

    /// <summary>Закрывает «сторожевое» подключение — после этого база в памяти исчезает.</summary>
    public void Dispose() => _keeper.Dispose();
}
