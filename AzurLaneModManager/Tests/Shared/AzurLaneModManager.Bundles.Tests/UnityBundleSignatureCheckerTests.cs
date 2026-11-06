using AzurLaneModManager.Bundles.Identity;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Bundles.Tests;

public sealed class UnityBundleSignatureCheckerTests
{
    private readonly UnityBundleSignatureChecker _checker = new UnityBundleSignatureChecker();

    [Fact]
    public void AFileThatStartsWithTheSignatureIsABundle()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = Write(directory, "gaoxiong_4", [.. "UnityFS"u8, 0, 0, 0, 8, 5, 1]);

        Assert.Equal(UnityBundleCheck.Bundle, _checker.Check(path));
    }

    [Theory]
    [InlineData(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10 })]
    [InlineData(new byte[] { (byte)'U', (byte)'n', (byte)'i', (byte)'t', (byte)'y' })]
    [InlineData(new byte[] { (byte)'u', (byte)'n', (byte)'i', (byte)'t', (byte)'y', (byte)'f', (byte)'s', 0 })]
    [InlineData(new byte[0])]
    public void AnImageAShortFileOrAnotherLetterCaseIsNot(byte[] content)
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string path = Write(directory, "not_a_bundle", content);

        Assert.Equal(UnityBundleCheck.NotBundle, _checker.Check(path));
    }

    [Fact]
    public void AFileThatIsGoneIsUnreadable()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();

        Assert.Equal(UnityBundleCheck.Unreadable, _checker.Check(Path.Combine(directory.Path, "gone")));
    }

    private static string Write(TemporaryDirectory directory, string name, byte[] content)
    {
        string path = Path.Combine(directory.Path, name);
        File.WriteAllBytes(path, content);

        return path;
    }
}
