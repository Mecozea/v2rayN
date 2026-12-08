namespace ServiceLib.Tests.Fmt;

public class NowhereFmtTests
{
    private const string Key = "0123456789abcdef0123456789abcdef";
    private static readonly string Pin = new('a', 64);

    [Test]
    public async Task RoundTrip_PreservesCarrierTrustAndName()
    {
        var link = $"nowhere://{Key}@[2001:db8::1]:8443?net=udp&morph=0&sni=relay.example&pin={Pin}#%E4%B8%AD%E6%96%87%2520%2B";
        var first = FmtHandler.ResolveConfig(link, out _);
        await first.Should().NotBeNull();
        var exported = FmtHandler.GetShareUri(first!);
        var second = FmtHandler.ResolveConfig(exported!, out _);
        await second.Should().NotBeNull();
        await second!.Address.Should().BeEqualTo("2001:db8::1");
        await second.Password.Should().BeEqualTo(Key);
        await second.GetProtocolExtra().NowhereCarrier.Should().BeEqualTo("udp");
        await second.GetProtocolExtra().NowhereMorph.Should().BeEqualTo(false);
        await second.GetProtocolExtra().NowherePin.Should().BeEqualTo(Pin);
        await second.Sni.Should().BeEqualTo("relay.example");
        await second.Remarks.Should().BeEqualTo("中文%20+");
        await second.IsValid().Should().BeTrue();
    }

    [Test]
    public async Task Defaults_AndDuplicateFirstValue_AreStable()
    {
        var item = NowhereFmt.Resolve($"NOWHERE://{Key}@relay.example:443?net=udp&net=tcp&morph=0&morph=invalid", out _);
        await item.Should().NotBeNull();
        await item!.GetProtocolExtra().NowhereCarrier.Should().BeEqualTo("udp");
        await item.GetProtocolExtra().NowhereMorph.Should().BeEqualTo(false);
        var defaults = NowhereFmt.Resolve($"nowhere://{Key}@relay.example:443", out _);
        await defaults.Should().NotBeNull();
        await defaults!.GetProtocolExtra().NowhereCarrier.Should().BeEqualTo("tcp");
        await defaults.GetProtocolExtra().NowhereMorph.Should().BeEqualTo(true);
    }

    [Test]
    [Arguments("?net=bad&net=tcp")]
    [Arguments("?net=")]
    [Arguments("??net=udp")]
    [Arguments("?morph=invalid&morph=1")]
    [Arguments("?morph=")]
    [Arguments("?grade=bad")]
    [Arguments("?grade=")]
    [Arguments("?cipher=bad")]
    [Arguments("?cipher=")]
    [Arguments("?grade=bad&grade=core")]
    [Arguments("?cipher=bad&cipher=aes")]
    [Arguments("?morph=0&grade=invalid")]
    [Arguments("?morph=0&cipher=invalid")]
    [Arguments("?pin=bad")]
    [Arguments("?morph=%2531")]
    [Arguments("?sni=hello%252eworld")]
    [Arguments("?pin=BAD")]
    [Arguments("?sni=127.0.0.1")]
    [Arguments("?sni=bad%20name")]
    [Arguments("?in=0.0.0.0:1080")]
    [Arguments("?rate=1")]
    [Arguments("?Net=tcp")]
    [Arguments("?unknown=future")]
    [Arguments("?morph=%ZZ")]
    [Arguments("#%FF")]
    [Arguments("/tcp:443")]
    [Arguments("/")]
    public async Task InvalidOptions_AreRejected(string suffix)
    {
        var item = NowhereFmt.Resolve($"nowhere://{Key}@relay.example:443{suffix}", out var error);
        await item.Should().BeNull();
        await error.Should().BeEqualTo(ResUI.ConfigurationFormatIncorrect);
    }

    [Test]
    [Arguments("nowhere://short@relay.example:443")]
    [Arguments("nowhere://0123456789abcdef0123456789abcdef@*:443")]
    [Arguments("nowhere://0123456789abcdef0123456789abcdef@%2A:443")]
    [Arguments("nowhere://0123456789ABCDEF0123456789abcdef@relay.example:443")]
    [Arguments("nowhere://0123456789abcdef0123456789abcdef:secret@relay.example:443")]
    [Arguments("nowhere://0123456789abcdef0123456789abcdef@0.0.0.0:443")]
    [Arguments("nowhere://0123456789abcdef0123456789abcdef@[::]:443")]
    [Arguments("nowhere://0123456789abcdef0123456789abcdef@relay.example:0")]
    [Arguments("nowhere://0123456789abcdef0123456789abcdef@relay.example")]
    public async Task InvalidEndpoint_AreRejected(string link)
    {
        await NowhereFmt.Resolve(link, out _).Should().BeNull();
    }

    [Test]
    public async Task ServiceUrl_IsLoopbackOnly_AndOmitsDisplayName()
    {
        var item = NowhereFmt.Resolve($"nowhere://{Key}@[2001:db8::1]:8443?net=udp&morph=0&pin={Pin}#secret-name", out _)!;
        var service = new Uri(NowhereFmt.BuildServiceUrl(item, 12345));
        await service.Scheme.Should().BeEqualTo("vector");
        await service.Port.Should().BeEqualTo(-1);
        await service.AbsolutePath.Should().BeEqualTo("/udp:8443");
        await service.Fragment.Should().BeEqualTo(string.Empty);
        var query = Utils.ParseQueryString(service.Query);
        await query["in"].Should().BeEqualTo("127.0.0.1:12345");
        await query["pin"].Should().BeEqualTo(Pin);
        await item.Address.Should().BeEqualTo("2001:db8::1");
        await item.Port.Should().BeEqualTo(8443);
    }

    [Test]
    public async Task Fragment_PreservesLiteralLeadingHash()
    {
        var item = NowhereFmt.Resolve($"nowhere://{Key}@relay.example:443##name", out _);
        await item.Should().NotBeNull();
        await item!.Remarks.Should().BeEqualTo("#name");
        var restored = NowhereFmt.Resolve(NowhereFmt.ToUri(item)!, out _);
        await restored!.Remarks.Should().BeEqualTo("#name");
    }

    [Test]
    public async Task DuplicateValue_IgnoresInvalidUtf8AfterValidFirstValue()
    {
        var item = NowhereFmt.Resolve($"nowhere://{Key}@relay.example:443?net=udp&net=%FF&morph=0&morph=%FF", out _);
        await item.Should().NotBeNull();
        await item!.GetProtocolExtra().NowhereCarrier.Should().BeEqualTo("udp");
        await item.GetProtocolExtra().NowhereMorph.Should().BeEqualTo(false);
    }

    [Test]
    public async Task CompactInput_Uses36DefaultsAndExportsExplicitSettings()
    {
        var link = $"nowhere://{Key}@relay.example:443";
        var item = NowhereFmt.Resolve(link, out _)!;
        await NowhereFmt.GetMorphGrade(item).Should().BeEqualTo("core");
        await NowhereFmt.GetMorphCipher(item).Should().BeEqualTo("aes");
        await NowhereFmt.ToUri(item).Should().BeEqualTo(link + "?net=tcp&morph=1&grade=core&cipher=aes");
        var runtime = Utils.ParseQueryString(new Uri(NowhereFmt.BuildServiceUrl(item, 12345)).Query);
        await runtime["grade"].Should().BeEqualTo("core");
        await runtime["cipher"].Should().BeEqualTo("aes");
    }

    [Test]
    [Arguments("tcp", true)]
    [Arguments("udp", true)]
    [Arguments("tcp", false)]
    [Arguments("udp", false)]
    public async Task SharedExport_AlwaysIncludesCarrierAndMorph(string carrier, bool morph)
    {
        var enabled = morph ? "1" : "0";
        var item = NowhereFmt.Resolve($"nowhere://{Key}@relay.example:443?net={carrier}&morph={enabled}#node", out _)!;
        var expected = $"nowhere://{Key}@relay.example:443?net={carrier}&morph={enabled}"
            + (morph ? "&grade=core&cipher=aes" : "") + "#node";
        // The common share exporter also supplies the QR-code payload.
        var exported = FmtHandler.GetShareUri(item);
        await exported.Should().BeEqualTo(expected);
        var restored = FmtHandler.ResolveConfig(exported!, out _)!;
        await restored.GetProtocolExtra().NowhereCarrier.Should().BeEqualTo(carrier);
        await restored.GetProtocolExtra().NowhereMorph.Should().BeEqualTo(morph);
        var runtime = Utils.ParseQueryString(new Uri(NowhereFmt.BuildServiceUrl(restored, 12345)).Query);
        await runtime["net"].Should().BeNull();
        await runtime["morph"].Should().BeEqualTo(enabled);
    }

    [Test]
    [Arguments("core", "aes")]
    [Arguments("core", "chacha")]
    [Arguments("full", "aes")]
    [Arguments("full", "chacha")]
    public async Task MorphOptions_SurviveSharePersistenceAndRuntime(string grade, string cipher)
    {
        var item = NowhereFmt.Resolve($"nowhere://{Key}@relay.example:443?grade={grade}&cipher={cipher}", out _)!;
        var persisted = JsonUtils.Deserialize<ProfileItem>(JsonUtils.Serialize(item))!;
        var roundTrip = NowhereFmt.Resolve(NowhereFmt.ToUri(persisted)!, out _)!;
        await NowhereFmt.GetMorphGrade(roundTrip).Should().BeEqualTo(grade);
        await NowhereFmt.GetMorphCipher(roundTrip).Should().BeEqualTo(cipher);
        var runtime = Utils.ParseQueryString(new Uri(NowhereFmt.BuildServiceUrl(roundTrip, 12345)).Query);
        await runtime["grade"].Should().BeEqualTo(grade);
        await runtime["cipher"].Should().BeEqualTo(cipher);
    }

    [Test]
    public async Task LegacyPersistedProfile_PreservesFullChachaWithoutRewritingData()
    {
        var item = new ProfileItem { ConfigType = EConfigType.Nowhere, Address = "relay.example", Port = 443, Password = Key };
        var original = item.ProtoExtra;
        var runtime = Utils.ParseQueryString(new Uri(NowhereFmt.BuildServiceUrl(item, 12345)).Query);
        await runtime["grade"].Should().BeEqualTo("full");
        await runtime["cipher"].Should().BeEqualTo("chacha");
        var restored = NowhereFmt.Resolve(NowhereFmt.ToUri(item)!, out _)!;
        await NowhereFmt.GetMorphGrade(restored).Should().BeEqualTo("full");
        await NowhereFmt.GetMorphCipher(restored).Should().BeEqualTo("chacha");
        await item.ProtoExtra.Should().BeEqualTo(original);
    }

    [Test]
    public async Task DisabledMorph_OmitsGradeAndCipherFromShareAndRuntime()
    {
        var item = NowhereFmt.Resolve($"nowhere://{Key}@relay.example:443?morph=0&grade=full&cipher=chacha", out _)!;
        foreach (var value in new[] { NowhereFmt.ToUri(item)!, NowhereFmt.BuildServiceUrl(item, 12345) })
        {
            var query = Utils.ParseQueryString(new Uri(value).Query);
            await query["morph"].Should().BeEqualTo("0");
            await query["grade"].Should().BeNull();
            await query["cipher"].Should().BeNull();
        }
    }

    [Test]
    public async Task DuplicateMorphOptions_UseTheFirstValue()
    {
        var item = NowhereFmt.Resolve($"nowhere://{Key}@relay.example:443?grade=full&grade=core&cipher=chacha&cipher=%FF", out _)!;
        await NowhereFmt.GetMorphGrade(item).Should().BeEqualTo("full");
        await NowhereFmt.GetMorphCipher(item).Should().BeEqualTo("chacha");
    }

    [Test]
    public async Task Persistence_PreservesProtocolOptions()
    {
        var item = NowhereFmt.Resolve($"nowhere://{Key}@relay.example:443?net=udp&morph=0&pin={Pin}", out _)!;
        var restored = JsonUtils.Deserialize<ProfileItem>(JsonUtils.Serialize(item))!;
        await NowhereFmt.ToUri(restored).Should().BeEqualTo(NowhereFmt.ToUri(item));
    }
}
