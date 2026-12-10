using Dapper;
using Microsoft.Data.Sqlite;

namespace GitSynchron.Infrastructure.Persistence;

/// <summary>Где лежит база данных журнала и как она создаётся при первом запуске.</summary>
public static class LogDatabase
{
    /// <summary>
    /// Путь к файлу базы по умолчанию:
    /// <c>папка данных пользователя\GitSynchron\gitsynchron.db</c>
    /// (на Windows это <c>C:\Users\Имя\AppData\Local</c>). Так база не лежит рядом с программой.
    /// </summary>
    public static string GetDefaultPath()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, "GitSynchron", "gitsynchron.db");
    }

    /// <summary>Строка подключения SQLite для файла базы.</summary>
    /// <param name="databasePath">Путь к файлу базы.</param>
    public static string BuildConnectionString(string databasePath)
    {
        return new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString();
    }

    /// <summary>
    /// Создаёт папку, файл базы и таблицу <c>Log</c>, если их ещё нет.
    /// Можно вызывать сколько угодно раз: <c>IF NOT EXISTS</c> ничего не ломает.
    /// </summary>
    /// <param name="databasePath">Путь к файлу базы.</param>
    public static void EnsureCreated(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        string? folder = Path.GetDirectoryName(databasePath);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        using var connection = new SqliteConnection(BuildConnectionString(databasePath));
        connection.Open();
        CreateSchema(connection);
    }

    /// <summary>
    /// Создаёт таблицу <c>Log</c> и индекс на уже открытом подключении и при необходимости
    /// добавляет столбец <c>OperationId</c> в старую таблицу.
    /// Отдельный метод нужен, чтобы ту же схему можно было создать и в базе в памяти (в тестах).
    /// </summary>
    /// <param name="connection">Открытое подключение к SQLite.</param>
    public static void CreateSchema(SqliteConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);

        connection.Execute(
            """
            CREATE TABLE IF NOT EXISTS Log (
                Id           INTEGER PRIMARY KEY AUTOINCREMENT,
                Timestamp    TEXT NOT NULL,
                Account      TEXT NOT NULL,
                Repository   TEXT NULL,
                Action       TEXT NOT NULL,
                Result       TEXT NOT NULL,
                ErrorMessage TEXT NULL,
                OperationId  TEXT NULL
            );
            """);

        // Миграция: у базы, созданной в старой версии, нет столбца OperationId. Добавляем его.
        AddOperationIdColumnIfMissing(connection);

        connection.Execute("CREATE INDEX IF NOT EXISTS IX_Log_OperationId ON Log (OperationId);");
    }

    /// <summary>
    /// Смотрит, какие столбцы есть в таблице <c>Log</c> (<c>PRAGMA table_info</c>),
    /// и при необходимости добавляет <c>OperationId</c>. Старые записи получат в нём <c>NULL</c>.
    /// </summary>
    private static void AddOperationIdColumnIfMissing(SqliteConnection connection)
    {
        IEnumerable<string> columns = connection.Query<string>("SELECT name FROM pragma_table_info('Log');");

        if (!columns.Contains("OperationId", StringComparer.OrdinalIgnoreCase))
        {
            connection.Execute("ALTER TABLE Log ADD COLUMN OperationId TEXT NULL;");
        }
    }
}
