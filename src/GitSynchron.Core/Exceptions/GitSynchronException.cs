namespace GitSynchron.Core.Exceptions;

/// <summary>Базовое исключение домена GitSynchron.</summary>
public class GitSynchronException : Exception
{
    /// <summary>Создаёт исключение с текстом для пользователя.</summary>
    /// <param name="message">Понятное пользователю сообщение (по-русски).</param>
    public GitSynchronException(string message) : base(message)
    {
    }

    /// <summary>Создаёт исключение с текстом и исходной ошибкой (она сохраняется для отладки).</summary>
    /// <param name="message">Понятное пользователю сообщение (по-русски).</param>
    /// <param name="innerException">Исходная ошибка, из-за которой возникло это исключение.</param>
    public GitSynchronException(string message, Exception innerException) : base(message, innerException)
    {
    }
}