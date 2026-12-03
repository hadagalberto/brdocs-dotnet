using Xunit;

namespace BrDocs.Tests;

/// <summary>
/// Interoperability tests for BR Codes produced by real-world generators (2026-12 maintainer
/// review, P1-1). Every payload below was produced outside this library and carries a correct
/// CRC-16/CCITT-FALSE; the expected values are the fields those generators actually encoded.
/// Field 59/60 are EMV "ans" (printable ASCII 0x20–0x7E), field 62 sub-fields 01–09 are limited
/// to 25 characters while 50–99 are templates, and unrestrictive GUI values are valid in the
/// unreserved 80–99 templates.
/// </summary>
public sealed class PixInteropTests
{
    // pix-payload-generator.net 1.0.21: a company name and city with punctuation.
    private const string GeneratorDotNet1 =
        "00020126360014BR.GOV.BCB.PIX0114+5511912345678520400005303986540525.905802BR5912LOJA X LTDA.6014RIO DE JANEIRO62100506ABC1236304F493";

    // pix-payload-generator.net 1.0.21: "&" in the merchant name.
    private const string GeneratorDotNet2 =
        "00020126330014BR.GOV.BCB.PIX01115299822472552040000530398654040.995802BR5909M&M DOCES6008CAMPINAS62060502T163048AFA";

    // Hand-built, valid per EMV: hyphen in field 59.
    private const string HandBuiltHyphen =
        "00020126400014br.gov.bcb.pix0118fulano@example.com5204000053039865802BR5913JOAO-PEDRO ME6009SAO PAULO62070503***6304C57D";

    // Hand-built: field 62 sub-field 50 is the BCB payment-system template, 30 characters long.
    private const string HandBuilt62Template =
        "00020126400014br.gov.bcb.pix0118fulano@example.com5204000053039865802BR5906FULANO6008BRASILIA62410503***50300017br.gov.bcb.brcode01051.0.063044840";

    // Hand-built: an unreserved template with a non-Pix GUI.
    private const string HandBuiltUnreservedGui =
        "00020126400014br.gov.bcb.pix0118fulano@example.com5204000053039865802BR5906FULANO6008BRASILIA62070503***80230014br.com.example0101x63045C0C";

    [Theory]
    [InlineData(GeneratorDotNet1)]
    [InlineData(GeneratorDotNet2)]
    [InlineData(HandBuiltHyphen)]
    [InlineData(HandBuilt62Template)]
    [InlineData(HandBuiltUnreservedGui)]
    public void Real_World_Payloads_Are_Valid_And_Round_Trip(string payload)
    {
        Assert.True(PixPayload.IsValid(payload));
        PixPayload parsed = PixPayload.Parse(payload);
        Assert.Equal(payload, parsed.ToString());
        Assert.Equal(payload, PixPayload.Parse(parsed.ToString()).ToString());
    }

    [Fact]
    public void A_Punctuated_Merchant_Name_Is_Exposed_Verbatim()
    {
        Assert.Equal("LOJA X LTDA.", PixPayload.Parse(GeneratorDotNet1).Name);
        Assert.Equal("M&M DOCES", PixPayload.Parse(GeneratorDotNet2).Name);
    }

    [Fact]
    public void A_Payment_System_Template_Is_Parsed_As_Nested_Tlv()
    {
        PixPayload parsed = PixPayload.Parse(HandBuilt62Template);
        PixTlv template = Assert.Single(parsed.AdditionalDataFields, field => field.Id == "50");
        Assert.True(template.IsTemplate);
        PixTlv gui = Assert.Single(template.Children!, child => child.Id == "00");
        Assert.Equal("br.gov.bcb.brcode", gui.Value);
        Assert.Equal("1.0.0", Assert.Single(template.Children!, child => child.Id == "01").Value);
    }

    [Fact]
    public void An_Unreserved_Template_Accepts_Any_Gui()
    {
        PixPayload parsed = PixPayload.Parse(HandBuiltUnreservedGui);
        PixTlv template = Assert.Single(parsed.UnreservedTemplates);
        Assert.Equal("80", template.Id);
        Assert.Equal("br.com.example", Assert.Single(template.Children!, child => child.Id == "00").Value);
    }

    [Fact]
    public void The_Builder_Accepts_Ordinary_Company_Names()
    {
        PixPayload payload = PixPayload.CreateStatic("fulano@example.com", "LOJA X LTDA.", "SAO PAULO").Build();
        Assert.Equal("LOJA X LTDA.", payload.Name);
        Assert.True(PixPayload.IsValid(payload.ToString()));
        Assert.Equal("M&M DOCES", PixPayload.CreateStatic("fulano@example.com", "M&M DOCES", "CAMPINAS").Build().Name);
    }

    [Fact]
    public void The_Existing_Limits_Still_Apply()
    {
        Assert.Throws<ArgumentException>(() =>
            PixPayload.CreateStatic("fulano@example.com", new string('N', 26), "SAO PAULO"));
        Assert.Throws<ArgumentException>(() =>
            PixPayload.CreateStatic("fulano@example.com", "LOJA", "SAO PAULO").WithAdditionalDataField("05", new string('x', 26)));
        Assert.Throws<ArgumentException>(() =>
            PixPayload.CreateStatic("fulano@example.com", "LOJA\u0001", "SAO PAULO"));
    }

    [Fact]
    public void The_Builder_Reproduces_The_Payment_System_Template_Vector()
    {
        // The hand-built vector above (CRC checked with an independent CRC16/CCITT-FALSE) is what
        // a static payload with the BCB 62-50 template must encode to, byte for byte.
        PixTlv brcode = PixTlv.CreateChildTemplate("50", new[]
        {
            PixTlv.Create("00", "br.gov.bcb.brcode"),
            PixTlv.Create("01", "1.0.0"),
        });
        PixPayload built = PixPayload.CreateStatic("fulano@example.com", "FULANO", "BRASILIA")
            .WithAdditionalDataTemplate(brcode)
            .Build();
        Assert.Equal(HandBuilt62Template, built.ToString());

        Assert.Throws<ArgumentException>(() => PixPayload.CreateStatic("fulano@example.com", "FULANO", "BRASILIA")
            .WithAdditionalDataTemplate(PixTlv.Create("50", "not a template")));
        Assert.Throws<ArgumentException>(() => PixPayload.CreateStatic("fulano@example.com", "FULANO", "BRASILIA")
            .WithAdditionalDataTemplate(PixTlv.CreateChildTemplate("50", new[] { PixTlv.Create("00", "café") })));
    }

    [Fact]
    public void A_Legacy_Free_Text_Payment_System_Sub_Field_Is_A_Leaf_For_Both_Validator_And_Decoder()
    {
        // "1234" starts like a TLV header but does not decompose (length 34 > 0 remaining), so the
        // validator and PixTlv both treat 62-50 as a free-text leaf; they must agree.
        string payload = Oracles.FixCrc(HandBuiltHyphen.Replace("62070503***", "62150503***50041234", StringComparison.Ordinal));
        Assert.True(PixPayload.IsValid(payload));
        PixTlv field = Assert.Single(PixPayload.Parse(payload).AdditionalDataFields, f => f.Id == "50");
        Assert.False(field.IsTemplate);
        Assert.Equal("1234", field.Value);
        Assert.Equal(payload, PixPayload.Parse(payload).ToString());
    }

    [Fact]
    public void Parsed_Payloads_Still_Enforce_The_Limits()
    {
        // CRCs repaired by the test suite's independent CRC16/CCITT-FALSE oracle.
        string name26 = Oracles.FixCrc(HandBuiltHyphen.Replace("5913JOAO-PEDRO ME", "5926" + new string('N', 26), StringComparison.Ordinal));
        string txid26 = Oracles.FixCrc(HandBuiltHyphen.Replace("62070503***", "62300526" + new string('T', 26), StringComparison.Ordinal));
        string control = Oracles.FixCrc(HandBuiltHyphen.Replace("JOAO-PEDRO ME", "JOAOPEDRO ME", StringComparison.Ordinal));
        string city16 = Oracles.FixCrc(HandBuiltHyphen.Replace("6009SAO PAULO", "6016" + new string('C', 16), StringComparison.Ordinal));
        foreach (string payload in new[] { name26, txid26, control, city16 })
        {
            Assert.False(PixPayload.IsValid(payload));
            Assert.Throws<FormatException>(() => PixPayload.Parse(payload));
        }
    }
}
