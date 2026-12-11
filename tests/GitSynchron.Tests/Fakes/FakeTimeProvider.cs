namespace GitSynchron.Tests.Fakes;

/// <summary>
/// Часы с заданным временем. <see cref="TimeProvider"/> встроен в .NET 8+, поэтому для подмены
/// времени не нужен отдельный NuGet-пакет: достаточно переопределить <see cref="GetUtcNow"/>.
/// </summary>
public sealed class FakeTimeProvider : TimeProvider
{
    /// <summary>Создаёт часы, которые всегда показывают <paramref name="now"/>.</summary>
    public FakeTimeProvider(DateTimeOffset now)
    {
        Now = now;
    }

    /// <summary>Текущее «время» часов.</summary>
    public DateTimeOffset Now { get; set; }

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => Now;
}
