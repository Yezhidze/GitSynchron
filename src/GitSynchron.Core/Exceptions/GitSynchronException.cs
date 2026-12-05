namespace GitSynchron.Core.Exceptions;

/// <summary>Базовое исключение домена GitSynchron.</summary>
public class GitSynchronException : Exception
{
    public GitSynchronException(string message) : base(message)
    {
    }

    public GitSynchronException(string message, Exception innerException) : base(message, innerException)
    {
    }
}