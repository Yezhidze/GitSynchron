using System.Text.Json.Serialization;

namespace GitSynchron.Core.Models.Accounts;

/// <summary>
/// Вид токена GitHub. Определяется по префиксу, с которого токен начинается.
/// В <c>accounts.json</c> хранится словом («Classic»), а не числом: файл остаётся читаемым.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TokenType
{
    /// <summary>Префикс не распознан (например, старый 40-символьный токен или токен приложения).</summary>
    Unknown = 0,

    /// <summary>Классический персональный токен, начинается с <c>ghp_</c>.</summary>
    Classic = 1,

    /// <summary>Токен с точной настройкой прав (fine-grained), начинается с <c>github_pat_</c>.</summary>
    FineGrained = 2,
}
