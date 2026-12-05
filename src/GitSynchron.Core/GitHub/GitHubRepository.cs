namespace GitSynchron.Core.GitHub;

public sealed record GitHubRepository(
    long Id,
    string Name,
    string FullName,
    string? Description,
    string? CloneUrl,
    bool IsPrivate,
    DateTimeOffset UpdatedAt);