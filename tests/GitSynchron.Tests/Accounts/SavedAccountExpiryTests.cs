using GitSynchron.Core.Models.Accounts;

namespace GitSynchron.Tests.Accounts;

/// <summary>Тесты предупреждения о сроке действия токена.</summary>
public sealed class SavedAccountExpiryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 12, 0, 0, TimeSpan.Zero);

    private static SavedAccount Expires(DateTimeOffset? at) => new() { Login = "me", ExpiresAt = at };

    [Fact]
    public void NoExpiry_NoWarning() => Assert.Null(Expires(null).GetExpiryWarning(Now));

    [Fact]
    public void FarExpiry_NoWarning() => Assert.Null(Expires(Now.AddDays(30)).GetExpiryWarning(Now));

    [Fact]
    public void ExpiresInThreeDays_WarnsWithDaysLeft()
    {
        string? warning = Expires(Now.AddDays(3)).GetExpiryWarning(Now);

        Assert.NotNull(warning);
        Assert.Contains("14.12.2026", warning);
        Assert.Contains("осталось дней: 3", warning);
    }

    [Fact]
    public void ExactlySevenDays_StillWarns() => Assert.NotNull(Expires(Now.AddDays(7)).GetExpiryWarning(Now));

    [Fact]
    public void Expired_SaysExpired()
    {
        string? warning = Expires(Now.AddDays(-1)).GetExpiryWarning(Now);

        Assert.Contains("истёк", warning);
    }
}
