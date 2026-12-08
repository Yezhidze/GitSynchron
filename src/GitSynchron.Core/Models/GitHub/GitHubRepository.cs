namespace GitSynchron.Core.Models.GitHub;

/// <summary>Модель репозитория GitHub, возвращаемая API.</summary>
public sealed record GitHubRepository(
    long Id,
    string Name,
    string FullName,
    string? Description,
    string? CloneUrl,
    bool IsPrivate,
    DateTimeOffset UpdatedAt);