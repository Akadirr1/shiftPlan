using System.Text.RegularExpressions;
using ShiftPlan.Api.Services;

namespace ShiftPlan.Tests;

public sealed class PasswordHasherTests
{
    private readonly PasswordHasher hasher = new();

    [Fact]
    public void Verify_CorrectPassword_ReturnsTrue()
    {
        var hash = hasher.Hash("guvenli-parola-123");

        Assert.True(hasher.Verify("guvenli-parola-123", hash));
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var hash = hasher.Hash("guvenli-parola-123");

        Assert.False(hasher.Verify("yanlis-parola-456", hash));
    }

    [Fact]
    public void Hash_SamePasswordTwice_ProducesDifferentHashesAndBothVerify()
    {
        const string password = "ayni-parola-123";

        var firstHash = hasher.Hash(password);
        var secondHash = hasher.Hash(password);

        Assert.NotEqual(firstHash, secondHash);
        Assert.True(hasher.Verify(password, firstHash));
        Assert.True(hasher.Verify(password, secondHash));
    }

    [Fact]
    public void Hash_ValidPassword_UsesArgon2idWithMinimumParametersAndExcludesPlaintext()
    {
        const string password = "gizli-parola-789";

        var hash = hasher.Hash(password);

        Assert.StartsWith("$argon2id$", hash, StringComparison.Ordinal);
        Assert.DoesNotContain(password, hash, StringComparison.Ordinal);

        var match = Regex.Match(hash, @"m=(\d+),t=(\d+),p=(\d+)");
        Assert.True(match.Success);

        var memoryKiB = int.Parse(match.Groups[1].Value);
        var iterations = int.Parse(match.Groups[2].Value);
        var parallelism = int.Parse(match.Groups[3].Value);

        Assert.True(memoryKiB >= 19456);
        Assert.True(iterations >= 2);
        Assert.Equal(1, parallelism);
    }
}
