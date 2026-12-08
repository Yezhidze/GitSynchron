using System.Text.Json.Serialization;

namespace GitSynchron.Core.Services;

internal sealed record GitHubRepositoryDto(
    [property: JsonPropertyName("id")] long Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("full_name")] string FullName,
    [property: JsonPropertyName("description")] string? Description,
    [property: JsonPropertyName("clone_url")] string? CloneUrl,
    [property: JsonPropertyName("private")] bool IsPrivate,
    [property: JsonPropertyName("updated_at")] DateTimeOffset? UpdatedAt);