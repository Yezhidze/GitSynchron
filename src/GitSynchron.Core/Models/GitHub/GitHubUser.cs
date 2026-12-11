using System.Text.Json.Serialization;

namespace GitSynchron.Core.Models.GitHub;

/// <summary>Текущий пользователь GitHub, которого возвращает <c>GET /user</c>. Нужен для проверки токена.</summary>
public sealed class GitHubUser
{
    /// <summary>Числовой идентификатор пользователя.</summary>
    [JsonPropertyName("id")]
    public long Id { get; init; }

    /// <summary>Логин пользователя на GitHub.</summary>
    [JsonPropertyName("login")]
    public string Login { get; init; } = string.Empty;

    /// <summary>Отображаемое имя; <c>null</c>, если пользователь его не указал.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }
}
