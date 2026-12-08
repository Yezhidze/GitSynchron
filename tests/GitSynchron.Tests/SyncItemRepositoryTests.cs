using GitSynchron.Core.Models.Data;
using GitSynchron.Infrastructure.Persistence;

namespace GitSynchron.Tests;

public sealed class SyncItemRepositoryTests : IDisposable
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"gitsynchron-tests-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        try
        {
            File.Delete(_dbPath);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public async Task Upsert_InsertsNewItem()
    {
        var repo = new SyncItemRepository($"Data Source={_dbPath}");

        var item = new SyncItem { FullName = "dotnet/runtime", LastSyncedAt = new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero) };
        await repo.UpsertAsync(item);

        var stored = await repo.GetByFullNameAsync("dotnet/runtime");
        Assert.NotNull(stored);
        Assert.Equal("dotnet/runtime", stored.FullName);
        Assert.Equal(item.LastSyncedAt, stored.LastSyncedAt);
    }

    [Fact]
    public async Task Upsert_UpdatesExistingItem()
    {
        var repo = new SyncItemRepository($"Data Source={_dbPath}");

        var original = new SyncItem { FullName = "dotnet/runtime", LastSyncedAt = new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero) };
        var updated = new SyncItem { FullName = "dotnet/runtime", LastSyncedAt = new DateTimeOffset(2026, 2, 2, 12, 0, 0, TimeSpan.Zero) };

        await repo.UpsertAsync(original);
        await repo.UpsertAsync(updated);

        var stored = await repo.GetByFullNameAsync("dotnet/runtime");
        Assert.NotNull(stored);
        Assert.Equal(updated.LastSyncedAt, stored.LastSyncedAt);

        var all = await repo.GetAllAsync();
        Assert.Single(all);
    }

    [Fact]
    public async Task GetByFullName_ReturnsNullWhenNotFound()
    {
        var repo = new SyncItemRepository($"Data Source={_dbPath}");

        var stored = await repo.GetByFullNameAsync("missing/repo");

        Assert.Null(stored);
    }
}