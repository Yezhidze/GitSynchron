using System.Globalization;
using System.Net.Http.Headers;

namespace GitSynchron.Core.Services;

/// <summary>
/// Разбор заголовков ответа GitHub, которые рассказывают о самом токене:
/// срок действия и права. Вынесен в отдельный класс, чтобы разбор можно было проверить без сети.
/// </summary>
public static class GitHubTokenHeaders
{
    /// <summary>Заголовок со сроком действия токена. Приходит только у токенов, у которых срок есть.</summary>
    public const string ExpirationHeader = "github-authentication-token-expiration";

    /// <summary>Заголовок с правами классического токена. У fine-grained токенов его нет или он пустой.</summary>
    public const string ScopesHeader = "X-OAuth-Scopes";

    /// <summary>Формат даты в заголовке срока: <c>2026-12-31 00:00:00 UTC</c> (слово UTC отрезается до разбора).</summary>
    private const string ExpirationFormat = "yyyy-MM-dd HH:mm:ss";

    /// <summary>Достаёт срок действия токена из ответа; <c>null</c>, если заголовка нет или он не разобрался.</summary>
    /// <param name="headers">Заголовки ответа.</param>
    public static DateTimeOffset? ReadExpiration(HttpResponseHeaders headers)
    {
        ArgumentNullException.ThrowIfNull(headers);
        return ParseExpiration(FirstValue(headers, ExpirationHeader));
    }

    /// <summary>Достаёт список прав токена из ответа; пустой список, если заголовка нет.</summary>
    /// <param name="headers">Заголовки ответа.</param>
    public static IReadOnlyList<string> ReadScopes(HttpResponseHeaders headers)
    {
        ArgumentNullException.ThrowIfNull(headers);
        return ParseScopes(FirstValue(headers, ScopesHeader));
    }

    /// <summary>
    /// Разбирает значение заголовка срока, например <c>2026-12-31 00:00:00 UTC</c>.
    /// Время считается UTC. Пустое или непонятное значение даёт <c>null</c>, а не ошибку:
    /// неразобранный срок не должен ломать вход.
    /// </summary>
    /// <param name="value">Значение заголовка или <c>null</c>.</param>
    public static DateTimeOffset? ParseExpiration(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string text = value.Trim();
        if (text.EndsWith("UTC", StringComparison.OrdinalIgnoreCase))
        {
            text = text[..^3].TrimEnd();
        }

        // AssumeUniversal: в тексте часового пояса нет, значит, это UTC, а не местное время компьютера.
        if (DateTimeOffset.TryParseExact(text, ExpirationFormat, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out DateTimeOffset exact))
        {
            return exact;
        }

        // Запасной вариант на случай, если GitHub поменяет формат (например, на ISO 8601).
        if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out DateTimeOffset loose))
        {
            return loose.ToUniversalTime();
        }

        return null;
    }

    /// <summary>
    /// Превращает строку <c>repo, delete_repo</c> в список <c>["repo", "delete_repo"]</c>.
    /// Для пустой или отсутствующей строки возвращает пустой список.
    /// </summary>
    /// <param name="value">Значение заголовка или <c>null</c>.</param>
    public static IReadOnlyList<string> ParseScopes(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Array.Empty<string>();
        }

        return value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static string? FirstValue(HttpResponseHeaders headers, string name) =>
        headers.TryGetValues(name, out IEnumerable<string>? values) ? values.FirstOrDefault() : null;
}
