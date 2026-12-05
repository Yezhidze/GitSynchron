namespace GitSynchron.Core.Data;

public interface ISyncItemRepository
{
    Task<IReadOnlyList<SyncItem>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<SyncItem?> GetByFullNameAsync(string fullName, CancellationToken cancellationToken = default);
    Task UpsertAsync(SyncItem item, CancellationToken cancellationToken = default);
}