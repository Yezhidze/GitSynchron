using System.Net;
using GitSynchron.Core.Exceptions;

namespace GitSynchron.Core.Services;

/// <summary>Какой запрос к GitHub выполнялся. Нужно, чтобы подобрать понятный текст ошибки.</summary>
public enum GitHubOperation
{
    /// <summary>Проверка токена (<c>GET /user</c>).</summary>
    CheckToken,

    /// <summary>Загрузка списка репозиториев (<c>GET /user/repos</c>).</summary>
    LoadRepositories,

    /// <summary>Удаление репозитория (<c>DELETE /repos/{owner}/{repo}</c>).</summary>
    DeleteRepository,
}

/// <summary>
/// Превращает ответ GitHub с ошибкой в <see cref="GitHubApiException"/> с понятным сообщением на русском.
/// </summary>
public static class GitHubErrorTranslator
{
    /// <summary>Сообщение, когда до GitHub не удалось достучаться (нет сети, DNS и т. п.).</summary>
    public const string NoInternetMessage =
        "Нет подключения к интернету или GitHub недоступен. Проверьте сеть и попробуйте ещё раз.";

    /// <summary>Сообщение, когда GitHub не ответил за отведённое время.</summary>
    public const string TimeoutMessage =
        "GitHub не ответил вовремя. Попробуйте ещё раз чуть позже.";

    /// <summary>Создаёт исключение по ответу GitHub с кодом ошибки.</summary>
    /// <param name="response">Ответ GitHub с неуспешным кодом.</param>
    /// <param name="operation">Какой запрос выполнялся.</param>
    /// <returns>Исключение с русским сообщением, HTTP-кодом и признаком лимита запросов.</returns>
    public static GitHubApiException FromResponse(HttpResponseMessage response, GitHubOperation operation)
    {
        int statusCode = (int)response.StatusCode;

        if (IsRateLimit(response))
        {
            return new GitHubApiException(GetRateLimitMessage(response), statusCode, isRateLimit: true);
        }

        string message;
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            message = "Токен неверный, отозван или просрочен. Создайте новый токен и войдите снова.";
        }
        else if (response.StatusCode == HttpStatusCode.Forbidden && operation == GitHubOperation.DeleteRepository)
        {
            message = "Нет прав на удаление. У токена должно быть право delete_repo, "
                + "а у вас — права администратора этого репозитория.";
        }
        else if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            message = "Доступ запрещён. Проверьте права токена (repo, read:org).";
        }
        else if (response.StatusCode == HttpStatusCode.NotFound && operation == GitHubOperation.DeleteRepository)
        {
            message = "Репозиторий не найден: возможно, он уже удалён или у токена нет к нему доступа.";
        }
        else if (response.StatusCode == HttpStatusCode.NotFound)
        {
            message = "GitHub не нашёл запрошенные данные.";
        }
        else if (statusCode >= 500)
        {
            message = $"Сервер GitHub временно недоступен (ошибка {statusCode}). Попробуйте позже.";
        }
        else
        {
            message = $"GitHub вернул ошибку {statusCode}.";
        }

        return new GitHubApiException(message, statusCode);
    }

    /// <summary>
    /// Лимит запросов: код 429 или код 403 с заголовком <c>X-RateLimit-Remaining: 0</c>.
    /// </summary>
    private static bool IsRateLimit(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return true;
        }

        return response.StatusCode == HttpStatusCode.Forbidden
            && GetHeader(response, "X-RateLimit-Remaining") == "0";
    }

    /// <summary>Текст про лимит; если GitHub прислал время сброса, показываем его.</summary>
    private static string GetRateLimitMessage(HttpResponseMessage response)
    {
        const string text = "Превышен лимит запросов к GitHub.";

        string? reset = GetHeader(response, "X-RateLimit-Reset");
        if (long.TryParse(reset, out long unixSeconds))
        {
            DateTimeOffset resetTime = DateTimeOffset.FromUnixTimeSeconds(unixSeconds).ToLocalTime();
            return $"{text} Попробуйте снова после {resetTime:HH:mm}.";
        }

        return $"{text} Подождите несколько минут и попробуйте снова.";
    }

    /// <summary>Возвращает первое значение заголовка ответа или <c>null</c>, если его нет.</summary>
    private static string? GetHeader(HttpResponseMessage response, string name)
    {
        if (response.Headers.TryGetValues(name, out IEnumerable<string>? values))
        {
            return values.FirstOrDefault();
        }

        return null;
    }
}
