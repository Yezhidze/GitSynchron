namespace GitSynchron.Core.GitHub;

public interface IGitHubApiClient
{
    Task<IReadOnlyList<GitHubRepository>> GetRepositoriesAsync(
        string owner, CancellationToken cancellationToken = default);
}