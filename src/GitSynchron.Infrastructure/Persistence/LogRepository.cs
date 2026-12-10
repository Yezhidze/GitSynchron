using System.Globalization;
using System.Text;
using Dapper;
using GitSynchron.Core.Abstractions.Journal;
using GitSynchron.Core.Models.Journal;
using Microsoft.Data.Sqlite;

namespace GitSynchron.Infrastructure.Persistence;

/// <summary>Журнал операций в SQLite. Запросы выполняются через Dapper.</summary>
public sealed class LogRepository : ILogRepository
{
    private const string SelectAllSql =
        "SELECT Id, Timestamp, Account, Repository, Action, Result, ErrorMessage FROM Log ORDER BY Timestamp DESC, Id DESC;";

    private readonly string _connectionString;

    /// <summary>
    /// Создаёт репозиторий. База и таблица <c>Log</c> уже должны существовать
    /// (см. <see cref="LogDatabase.EnsureCreated"/>).
    /// </summary>
    /// <param name="connectionString">Строка подключения SQLite.</param>
    public LogRepository(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    /// <inheritdoc />
    public async Task AddEntryAsync(LogEntry entry, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(entry);

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(ct);

        // Значения передаются параметрами (@...), а не вставляются в текст запроса:
        // так в журнал нельзя внедрить SQL, а кавычки в тексте ошибки ничего не ломают.
        await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO Log (Timestamp, Account, Repository, Action, Result, ErrorMessage)
            VALUES (@Timestamp, @Account, @Repository, @Action, @Result, @ErrorMessage);
            """,
            new
            {
                // Время храним в UTC в формате ISO 8601: такие строки сортируются как даты.
                Timestamp = entry.Timestamp.UtcDateTime.ToString("O", CultureInfo.InvariantCulture),
                entry.Account,
                entry.Repository,
                Action = entry.Action.ToString(),
                Result = entry.Result.ToString(),
                entry.ErrorMessage,
            },
            cancellationToken: ct));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LogEntry>> GetEntriesAsync(CancellationToken ct = default)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(ct);

        IEnumerable<LogRow> rows =
            await connection.QueryAsync<LogRow>(new CommandDefinition(SelectAllSql, cancellationToken: ct));

        var entries = new List<LogEntry>();
        foreach (LogRow row in rows)
        {
            entries.Add(row.ToEntry());
        }

        return entries;
    }

    /// <inheritdoc />
    public async Task<int> ExportCsvAsync(string filePath, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        IReadOnlyList<LogEntry> entries = await GetEntriesAsync(ct);

        // UTF8Encoding(true) добавляет в начало файла BOM: по нему Excel понимает, что это UTF-8.
        await using var writer = new StreamWriter(filePath, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        await writer.WriteAsync(CsvWriter.BuildLine("Дата и время", "Аккаунт", "Репозиторий", "Действие", "Результат", "Ошибка"));

        foreach (LogEntry entry in entries)
        {
            ct.ThrowIfCancellationRequested();

            string time = entry.Timestamp.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            await writer.WriteAsync(CsvWriter.BuildLine(
                time, entry.Account, entry.Repository, entry.ActionText, entry.ResultText, entry.ErrorMessage));
        }

        return entries.Count;
    }

    /// <summary>
    /// Строка таблицы в «сыром» виде. Dapper заполняет её по именам столбцов,
    /// а потом мы сами переводим текст в дату и перечисления.
    /// </summary>
    private sealed class LogRow
    {
        public long Id { get; set; }

        public string Timestamp { get; set; } = string.Empty;

        public string Account { get; set; } = string.Empty;

        public string? Repository { get; set; }

        public string Action { get; set; } = string.Empty;

        public string Result { get; set; } = string.Empty;

        public string? ErrorMessage { get; set; }

        public LogEntry ToEntry()
        {
            return new LogEntry
            {
                Id = Id,
                Timestamp = DateTimeOffset.Parse(Timestamp, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
                Account = Account,
                Repository = Repository,
                Action = Enum.Parse<LogAction>(Action),
                Result = Enum.Parse<LogResult>(Result),
                ErrorMessage = ErrorMessage,
            };
        }
    }
}
