using PentisGame.Data;

namespace PentisGame.Tests;

public class KeywordProtectorTests
{
    [Fact]
    public void HashKeyword_DoesNotEmbedRawKeyword()
    {
        const string keyword = "secret123";
        var (salt, hash) = KeywordProtector.HashKeyword(keyword);
        Assert.DoesNotContain(keyword, salt, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(keyword, hash, StringComparison.OrdinalIgnoreCase);
        Assert.True(KeywordProtector.Verify(keyword, salt, hash));
        Assert.False(KeywordProtector.Verify("wrong", salt, hash));
    }

    [Fact]
    public void SameKeyword_DifferentSalts_DifferentHashes()
    {
        var a = KeywordProtector.HashKeyword("pentis");
        var b = KeywordProtector.HashKeyword("pentis");
        Assert.NotEqual(a.SaltHex, b.SaltHex);
        Assert.NotEqual(a.HashHex, b.HashHex);
        Assert.True(KeywordProtector.Verify("pentis", a.SaltHex, a.HashHex));
        Assert.True(KeywordProtector.Verify("pentis", b.SaltHex, b.HashHex));
    }
}
