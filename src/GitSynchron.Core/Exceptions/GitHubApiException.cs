namespace GitSynchron.Core.Exceptions;

/// <summary>Исключение, возникающее при ошибке обращения к GitHub API.</summary>
public sealed class GitHubApiException : GitSynchronException
{
    public GitHubApiException(string message) : base(message)
    {
    }

    public GitHubApiException(string message, Exception innerException) : base(message, innerException)
    {
    }
}