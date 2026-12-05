namespace GitSynchron.Core.Data;

public sealed class SyncItem
{
    public long Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public DateTimeOffset LastSyncedAt { get; set; }

    public override string ToString() => FullName;
}