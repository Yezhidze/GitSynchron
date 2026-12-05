using GitSynchron.Core.Models.GitHub;

namespace GitSynchron.Core.Abstractions.GitHub;

/// <summary>Клиент GitHub API.</summary>
public interface IGitHubApiClient
{
    Task<IReadOnlyList<GitHubRepository>> GetRepositoriesAsync(
        string owner, CancellationToken cancellationToken = default);
}