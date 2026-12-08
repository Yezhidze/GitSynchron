using System.Data;
using System.Globalization;
using Dapper;
using GitSynchron.Core.Abstractions.Data;
using GitSynchron.Core.Models.Data;
using Microsoft.Data.Sqlite;

namespace GitSynchron.Infrastructure.Persistence;

/// <summary>SQLite-репозиторий записей синхронизации (Dapper).</summary>
public sealed class SyncItemRepository : ISyncItemRepository
{
    private readonly string _connectionString;

    static SyncItemRepository()
    {
        SqlMapper.AddTypeHandler(new DateTimeOffsetHandler());
    }

    public SyncItemRepository(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    public async Task<IReadOnlyList<SyncItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        var rows = await connection.QueryAsync<SyncItem>(
            "SELECT Id, FullName, LastSyncedAt FROM SyncItems ORDER BY FullName;").ConfigureAwait(false);

        return rows.ToArray();
    }

    public async Task<SyncItem?> GetByFullNameAsync(string fullName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fullName);

        await using var connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        return await connection.QueryFirstOrDefaultAsync<SyncItem>(
            "SELECT Id, FullName, LastSyncedAt FROM SyncItems WHERE FullName = @FullName;",
            new { FullName = fullName }).ConfigureAwait(false);
    }

    public async Task UpsertAsync(SyncItem item, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);

        await using var connection = await OpenConnectionAsync(cancellationToken).ConfigureAwait(false);

        await connection.ExecuteAsync(
            """
            INSERT INTO SyncItems (FullName, LastSyncedAt) VALUES (@FullName, @LastSyncedAt)
            ON CONFLICT(FullName) DO UPDATE SET LastSyncedAt = excluded.LastSyncedAt;
            """,
            new { item.FullName, LastSyncedAt = item.LastSyncedAt.ToString("O") }).ConfigureAwait(false);
    }

    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await connection.ExecuteAsync(
            """
            CREATE TABLE IF NOT EXISTS SyncItems (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FullName TEXT NOT NULL UNIQUE,
                LastSyncedAt TEXT NOT NULL
            );
            """).ConfigureAwait(false);

        return connection;
    }
}

internal sealed class DateTimeOffsetHandler : SqlMapper.TypeHandler<DateTimeOffset>
{
    public override void SetValue(IDbDataParameter parameter, DateTimeOffset value)
    {
        parameter.Value = value.ToString("O", CultureInfo.InvariantCulture);
    }

    public override DateTimeOffset Parse(object value) =>
        DateTimeOffset.Parse(
            Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty,
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind);
}