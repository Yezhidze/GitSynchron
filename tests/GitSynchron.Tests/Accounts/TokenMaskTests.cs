using GitSynchron.Core.Models.Accounts;

namespace GitSynchron.Tests.Accounts;

/// <summary>Тесты <see cref="TokenMask"/>: вид токена и «хвост» из последних четырёх символов.</summary>
public sealed class TokenMaskTests
{
    [Fact]
    public void ClassicToken_HasClassicType_AndLastFourChars()
    {
        TokenMask mask = TokenMask.From("ghp_abcdefghijklmnopqrstuvwxyz0123a1b2");

        Assert.Equal(TokenType.Classic, mask.Type);
        Assert.Equal("a1b2", mask.Tail);
        Assert.Equal("ghp_", mask.Prefix);
    }

    [Fact]
    public void FineGrainedToken_HasFineGrainedType()
    {
        TokenMask mask = TokenMask.From("github_pat_11ABCDEFG0abcdefghijkl_zzzz9876");

        Assert.Equal(TokenType.FineGrained, mask.Type);
        Assert.Equal("9876", mask.Tail);
        Assert.Equal("github_pat_", mask.Prefix);
    }

    [Fact]
    public void TokenWithoutKnownPrefix_IsUnknown_WithEmptyPrefix()
    {
        TokenMask mask = TokenMask.From("0123456789abcdef0123456789abcdef01234567");

        Assert.Equal(TokenType.Unknown, mask.Type);
        Assert.Equal("4567", mask.Tail);
        Assert.Equal(string.Empty, mask.Prefix);
    }

    [Fact]
    public void SpacesAroundToken_AreIgnored()
    {
        TokenMask mask = TokenMask.From("   ghp_abcdefgh1234  ");

        Assert.Equal(TokenType.Classic, mask.Type);
        Assert.Equal("1234", mask.Tail);
    }

    [Fact]
    public void PrefixIsCaseSensitive()
    {
        Assert.Equal(TokenType.Unknown, TokenMask.From("GHP_abcdefgh1234").Type);
    }

    [Fact]
    public void TooShortToken_GivesNoTail()
    {
        TokenMask mask = TokenMask.From("ghp_123");

        Assert.Equal(TokenType.Classic, mask.Type);
        Assert.Equal(string.Empty, mask.Tail);
    }

    [Fact]
    public void Mask_DoesNotContainTheWholeToken()
    {
        const string token = "ghp_SECRETSECRETSECRETSECRETa1b2";

        TokenMask mask = TokenMask.From(token);

        Assert.DoesNotContain("SECRET", mask.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyToken_IsRejected(string token)
    {
        Assert.Throws<ArgumentException>(() => TokenMask.From(token));
    }
}
