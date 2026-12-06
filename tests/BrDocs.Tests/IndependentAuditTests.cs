using Xunit;

namespace BrDocs.Tests;

public sealed class IndependentAuditTests
{
    private const string Static = "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***";
    private const string Dynamic = "00020101021226700014br.gov.bcb.pix2548pix.example.com/8b3da2f39a4140d1a91abd93113bd4415204000053039865802BR5913Fulano de Tal6008BRASILIA";

    [Theory]
    [InlineData("91936f34-e432-4050-b89a-9a736bb61b59", true)]
    [InlineData("91936f34-e432-1050-b89a-9a736bb61b59", false)]
    [InlineData("91936f34-e432-4050-789a-9a736bb61b59", false)]
    [InlineData("00000000-0000-0000-0000-000000000000", false)]
    [InlineData("123e4567-e12b-12d1-a456-426655440000", true)]
    [InlineData("123e4567-e89b-12d3-a456-426655440000", true)]
    public void Evp_checks_version_and_variant_except_for_the_published_BCB_vectors(string key, bool valid)
    {
        // SPEC.md and RFC 9562 §5.4: the version nibble is 4 and the variant starts
        // with bits 10. The two literal exceptions are the BCB BR Code and DICT examples.
        Assert.Equal(valid, PixKey.IsEvp(key));
        Assert.Equal(valid ? PixKeyKind.Evp : null, PixKey.Detect(key));
        Span<char> canonical = stackalloc char[36];
        Assert.Equal(valid, PixKey.TryNormalize(key, canonical, out _));
    }

    [Fact]
    public void Boleto_decode_excludes_dates_beyond_DateOnly()
    {
        // SPEC.md and FEBRABAN Annex VI: factors advance by one each day; later
        // cycles are 9000 days apart. A factor for the day after 9999-12-31 has
        // no representable candidate in the [-3000,+5500] window.
        const int factorOnLastDay = 6755;
        Assert.True(Boleto.TryDecode(factorOnLastDay, DateOnly.MaxValue, out DateOnly lastDay));
        Assert.Equal(new DateOnly(9999, 12, 31), lastDay);
        Assert.False(Boleto.TryDecode(factorOnLastDay + 1, DateOnly.MaxValue, out _));
        Assert.Throws<FormatException>(() => Boleto.Decode(factorOnLastDay + 1, DateOnly.MaxValue));
    }

    [Fact]
    public void Pix_amount_and_reference_label_are_ignored_for_dynamic_codes()
    {
        // BCB Manual de Padrões para Iniciação do Pix §2.7: these values come
        // from the location response, even if the BR Code carries them.
        string text = WithCrc(Dynamic + "5406100.5062130509PEDIDO123");
        PixPayload payload = PixPayload.Parse(text);
        Assert.Null(payload.Amount);
        Assert.Equal("***", payload.Txid);
        Assert.Equal("100.50", Assert.Single(payload.Fields, field => field.Id == "54").Value);
        Assert.Equal("PEDIDO123", Assert.Single(payload.AdditionalDataFields).Value);
        Assert.Equal(text, payload.ToString());
    }

    [Theory]
    [InlineData("pix.example.com")]
    [InlineData("/charge")]
    [InlineData("pix.example.com@elsewhere.example/charge")]
    [InlineData("pix.example.com/charge#fragment")]
    [InlineData("pix..example.com/charge")]
    [InlineData("127.0.0.1/charge")]
    public void Pix_locations_require_a_dns_host_and_charge_path(string location)
    {
        // BCB Manual de Segurança do SFN, vol. II §4: the location has an FQDN
        // and a charge path. RFC 3986 §§3.2, 3.3, and 3.5 separate authority,
        // path and fragment. A fragment is never sent to the charge server.
        string account = Oracles.Tlv("26", "0014br.gov.bcb.pix" + Oracles.Tlv("25", location));
        string text = WithCrc("000201" + account + "5204000053039865802BR5906FULANO6008BRASILIA");
        Assert.Equal(PixParseErrorCode.LocationInvalid, PixPayload.Validate(text).Code);
        Assert.Throws<ArgumentException>(() => PixPayload.CreateDynamic(location, "FULANO", "BRASILIA"));
    }

    [Fact]
    public void Pix_location_preserves_https_path_and_query()
    {
        // RFC 3986 §§3.3 and 3.4 allow percent-encoded path and query components.
        const string location = "pix.example.com/c%2Fharge?from=app";
        PixPayload payload = PixPayload.CreateDynamic("https://" + location, "FULANO", "BRASILIA").Build();
        Assert.Equal(location, PixPayload.Parse(payload.ToString()).Location);
        Assert.Throws<ArgumentException>(() => PixPayload.CreateDynamic("http://" + location, "FULANO", "BRASILIA"));
    }

    [Fact]
    public void Pix_crc_covers_utf8_bytes_in_the_language_field()
    {
        // EMV QRCPS-MPM v1.1 §§4.4 and 4.11: CRC covers the encoded data,
        // including the UTF-8 alternative merchant name in field 64.
        string text = WithCrc(Static + "64130002pt0103São");
        PixPayload parsed = PixPayload.Parse(text);
        Assert.Equal("0002pt0103São", Assert.Single(parsed.Fields, field => field.Id == "64").Value);
        Assert.Equal(text, parsed.ToString());
        Assert.False(PixPayload.IsValid(WithCrc(Static + "64130002pt0103S\uD800o")));
    }

    [Theory]
    [InlineData("ČĂFE ḌOIS")]
    [InlineData("C\u030CA\u0306FE D\u0323OIS")]
    public void Pix_text_normalizes_canonically_equivalent_Latin_accents(string text)
    {
        // Unicode UAX #15 Form D: Č = C + U+030C, Ă = A + U+0306, Ḍ = D + U+0323.
        // Stripping the combining marks from either spelling leaves the same ASCII fields.
        PixPayload payload = PixPayload.CreateStatic("payer@example.com", text, text)
            .WithDescription(text)
            .Build();
        Assert.Equal("CAFE DOIS", payload.Name);
        Assert.Equal("CAFE DOIS", payload.City);
        Assert.Equal("CAFE DOIS", payload.Description);
        Assert.Throws<ArgumentException>(() => PixPayload.CreateStatic("payer@example.com", "ŁOJA", "BRASILIA"));
    }

    [Fact]
    public void Decoded_Pix_fields_cannot_be_mutated_after_crc_validation()
    {
        // BCB §2.6.3: changing a data object after CRC verification invalidates
        // the checksum. A read-only view must prevent mutation via interface casts.
        string text = Static + "63041D3D";
        PixPayload parsed = PixPayload.Parse(text);
        Assert.Throws<NotSupportedException>(() => ((IList<PixTlv>)parsed.Fields).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<PixTlv>)parsed.MerchantAccountFields).Clear());
        Assert.Equal(text, parsed.ToString());
    }

    [Fact]
    public void Pix_template_creation_rejects_duplicate_child_ids()
    {
        // EMV QRCPS-MPM v1.1 §4.3: each ID is unique within a template.
        PixTlv[] children = [PixTlv.CreateChild("00", "br.gov.bcb.pix"), PixTlv.CreateChild("00", "br.gov.bcb.pix")];
        Assert.Throws<ArgumentException>(() => PixTlv.CreateTemplate("26", children));
        Assert.Throws<ArgumentException>(() => PixTlv.CreateChildTemplate("50", children));
        Assert.False(PixTlv.TryParse("26360014br.gov.bcb.pix0014br.gov.bcb.pix", out _));
    }

    [Fact]
    public void A_Pix_template_stops_reading_children_at_its_declared_limit()
    {
        // Two length digits can hold at most 99 characters. Two 54-character
        // encoded children already exceed the limit. The third must never be read.
        static IEnumerable<PixTlv> Children()
        {
            yield return PixTlv.CreateChild("01", new string('A', 50));
            yield return PixTlv.CreateChild("02", new string('B', 50));
            throw new InvalidOperationException("Enumeration passed the maximum template length.");
        }
        Assert.Throws<ArgumentException>(() => PixTlv.CreateTemplate("26", Children()));
        Assert.Throws<ArgumentException>(() => PixTlv.CreateChildTemplate("50", Children()));
    }

    [Fact]
    public void Invalid_Pix_text_cannot_disclose_a_short_key_or_create_a_new_log_line()
    {
        // A malformed string can be shorter than the ordinary preview, or
        // can begin with a key instead of a TLV header. Neither is safe to log.
        const string text = "person@example.com\r\nforged";
        PixParseError error = PixPayload.Validate(text);
        Assert.Equal(PixParseErrorCode.InvalidId, error.Code);
        Assert.Contains("data object ID", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("person", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain('\r', error.Message);
        Assert.DoesNotContain('\n', error.Message);
        Assert.DoesNotContain("charge#fragment", Assert.Throws<ArgumentException>(() =>
            PixPayload.CreateDynamic("pix.example.com/charge#fragment", "FULANO", "BRASILIA")).Message,
            StringComparison.Ordinal);
    }

    [Fact]
    public void Personal_document_error_does_not_copy_a_large_malformed_value()
    {
        // The preview has at most 32 characters regardless of input size.
        // Warm the exception path before measuring allocation on this thread.
        string invalid = "529\r\n" + new string('9', 512 * 1024) + "-26";
        _ = Assert.Throws<FormatException>(() => Cpf.Parse(invalid));
        long before = GC.GetAllocatedBytesForCurrentThread();
        FormatException exception = Assert.Throws<FormatException>(() => Cpf.Parse(invalid));
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.InRange(allocated, 0, 16 * 1024);
        Assert.Contains("529", exception.Message, StringComparison.Ordinal);
        Assert.EndsWith("-26' is not a valid CPF.", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain('\r', exception.Message);
        Assert.DoesNotContain('\n', exception.Message);
        Assert.DoesNotContain("999", exception.Message, StringComparison.Ordinal);
    }

    private static string WithCrc(string body) => Oracles.FixCrc(body + "63040000");
}
