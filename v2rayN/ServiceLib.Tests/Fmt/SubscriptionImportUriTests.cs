namespace ServiceLib.Tests.Fmt;

public class SubscriptionImportUriTests
{
    [Test]
    public async Task NestedUrlAndNameAreDecodedExactlyOnce()
    {
        const string url = "https://sub.example/sub/portal?token=a%2Bb%25&carrier=tcp#section";
        const string name = "Avaulon 订阅 + test";
        var value = $"v2rayn://install-sub?url={Uri.EscapeDataString(url)}&name={Uri.EscapeDataString(name)}";

        await SubscriptionImportUri.TryParse(value, out var request).Should().BeTrue();
        await request!.Url.Should().BeEqualTo(url);
        await request.Name.Should().BeEqualTo(name);
    }

    [Test]
    public async Task MissingNameUsesSubscriptionHost()
    {
        var value = $"v2rayn://install-sub?url={Uri.EscapeDataString("https://sub.example/sub?token=example")}";

        await SubscriptionImportUri.TryParse(value, out var request).Should().BeTrue();
        await request!.Name.Should().BeEqualTo("sub.example");
    }

    [Test]
    public async Task RejectsOversizedActivationBeforeDecoding()
    {
        var value = "v2rayn://install-sub?url=https%3A%2F%2Fsub.example&name="
            + new string('a', SubscriptionImportUri.MaxLength);

        await SubscriptionImportUri.TryParse(value, out var request).Should().BeFalse();
        await request.Should().BeNull();
    }

    [Test]
    [Arguments("v2rayn://vless/encoded-profile")]
    [Arguments("v2rayng://install-sub?url=https%3A%2F%2Fsub.example")]
    [Arguments("v2rayn://install-sub/extra?url=https%3A%2F%2Fsub.example")]
    [Arguments("v2rayn://install-sub?url=file%3A%2F%2F%2Fetc%2Fpasswd")]
    [Arguments("v2rayn://install-sub?url=data%3Atext%2Fplain%2Cexample")]
    [Arguments("v2rayn://install-sub?url=https%3A%2F%2Fuser%3Apass%40sub.example")]
    [Arguments("v2rayn://install-sub?url=https%3A%2F%2Fsub.example&name=bad%0Aname")]
    [Arguments("v2rayn://install-sub?name=missing-url")]
    public async Task RejectsUnsupportedOrInvalidImport(string value)
    {
        await SubscriptionImportUri.TryParse(value, out var request).Should().BeFalse();
        await request.Should().BeNull();
    }
}
