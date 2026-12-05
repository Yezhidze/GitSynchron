namespace GitSynchron.Core.Models.Data;

/// <summary>Запись о репозитории, отслеживаемая синхронизацией.</summary>
public sealed class SyncItem
{
    public long Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public DateTimeOffset LastSyncedAt { get; set; }

    public override string ToString() => FullName;
}