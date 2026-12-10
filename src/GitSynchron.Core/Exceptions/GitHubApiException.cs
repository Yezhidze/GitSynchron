namespace GitSynchron.Core.Exceptions;

/// <summary>Исключение, возникающее при ошибке обращения к GitHub API.</summary>
public sealed class GitHubApiException : GitSynchronException
{
    /// <summary>Создаёт исключение только с сообщением.</summary>
    /// <param name="message">Понятное пользователю описание ошибки.</param>
    public GitHubApiException(string message) : base(message)
    {
    }

    /// <summary>Создаёт исключение с HTTP-кодом ответа GitHub.</summary>
    /// <param name="message">Понятное пользователю описание ошибки.</param>
    /// <param name="statusCode">HTTP-код ответа, например 401, 403 или 404.</param>
    /// <param name="isRateLimit">Ошибка вызвана превышением лимита запросов.</param>
    public GitHubApiException(string message, int? statusCode, bool isRateLimit = false) : base(message)
    {
        StatusCode = statusCode;
        IsRateLimit = isRateLimit;
    }

    /// <summary>Создаёт исключение, оборачивающее внутреннюю ошибку (например, отсутствие сети).</summary>
    /// <param name="message">Понятное пользователю описание ошибки.</param>
    /// <param name="innerException">Исходное исключение.</param>
    public GitHubApiException(string message, Exception innerException) : base(message, innerException)
    {
        // Этот конструктор используется только для сбоев связи: нет сети или истёк таймаут.
        IsNetworkError = true;
    }

    /// <summary>HTTP-код ответа GitHub; <c>null</c>, если ответа не было (нет сети).</summary>
    public int? StatusCode { get; }

    /// <summary>Истина, если запрос отклонён из-за лимита запросов GitHub.</summary>
    public bool IsRateLimit { get; }

    /// <summary>Истина, если до GitHub не удалось достучаться: нет интернета или истёк таймаут.</summary>
    public bool IsNetworkError { get; }
}
