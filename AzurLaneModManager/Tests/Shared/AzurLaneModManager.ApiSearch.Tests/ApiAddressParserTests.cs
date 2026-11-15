using AzurLaneModManager.ApiSearch.Addresses;

namespace AzurLaneModManager.ApiSearch.Tests;

public sealed class ApiAddressParserTests
{
    // The Api's default port as text, for the addresses below; an attribute takes only constants, so it cannot be built from ApiDiscovery.DefaultPort.
    private const string DefaultPort = "36363";

    private readonly ApiAddressParser _parser = new ApiAddressParser();

    [Theory]
    [InlineData("192.168.1.20", "http://192.168.1.20:" + DefaultPort + "/")]
    [InlineData("  192.168.1.20  ", "http://192.168.1.20:" + DefaultPort + "/")]
    [InlineData("192.168.1.20:6000", "http://192.168.1.20:6000/")]
    [InlineData("raspberrypi.local", "http://raspberrypi.local:" + DefaultPort + "/")]
    [InlineData("http://192.168.1.20", "http://192.168.1.20:" + DefaultPort + "/")]
    [InlineData("http://192.168.1.20:80", "http://192.168.1.20/")]
    [InlineData("http://localhost:6000/mods", "http://localhost:6000/")]
    public void ReadsATypedAddress(string address, string expected)
    {
        Assert.True(_parser.TryParse(address, out Uri? baseUri));
        Assert.Equal(new Uri(expected), baseUri);
    }

    // Only a colon between the host and the path is a port: not one in the path, the user name and password, or an IPv6 address.
    [Theory]
    [InlineData("raspberrypi.local:", "http://raspberrypi.local:" + DefaultPort + "/")]
    [InlineData("http://raspberrypi.local/a:b", "http://raspberrypi.local:" + DefaultPort + "/")]
    [InlineData("http://user:password@raspberrypi.local", "http://raspberrypi.local:" + DefaultPort + "/")]
    [InlineData("http://user:password@raspberrypi.local:6000", "http://raspberrypi.local:6000/")]
    [InlineData("http://[fe80::1]", "http://[fe80::1]:" + DefaultPort + "/")]
    [InlineData("http://[fe80::1]:6000", "http://[fe80::1]:6000/")]
    public void UsesTheDefaultPortUnlessAPortIsTyped(string address, string expected)
    {
        Assert.True(_parser.TryParse(address, out Uri? baseUri));
        Assert.Equal(new Uri(expected), baseUri);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("https://192.168.1.20")]
    [InlineData("ftp://192.168.1.20")]
    [InlineData("192.168.1.20:notaport")]
    public void RefusesWhatIsNotAnHttpAddress(string address)
    {
        Assert.False(_parser.TryParse(address, out Uri? baseUri));
        Assert.Null(baseUri);
    }
}
