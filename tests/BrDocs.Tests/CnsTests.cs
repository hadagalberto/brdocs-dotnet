using Xunit;

namespace BrDocs.Tests;

/// <summary>
/// CNS (Cartão Nacional de Saúde) vectors.
/// </summary>
/// <remarks>
/// <para>
/// Rule source: ANS, "Algoritmos Aplicativo de carga SIB-XML", item 4 (CNS) — the
/// <c>validaCns</c> (definitive) and <c>validaCnsProv</c> (provisional) routines,
/// https://www.gov.br/ans/pt-br/arquivos/assuntos/espaco-da-operadora-de-plano-de-saude/aplicativos-ans/sib/sibalgoritmosxml1002072026.pdf.
/// The first-digit gate (1/2 definitive, 7/8/9 provisional) follows the DATASUS convention as
/// implemented by validate-docbr 2.0.1; the ANS routine itself accepts either rule for any first
/// digit, so the "wrong first digit" negatives below are validate-docbr's verdict, not the ANS one.
/// </para>
/// <para>
/// All numbers are synthetic (sequential or arbitrary 11-digit bases such as 10000000001 or
/// 12345678901), not real people's cards. Each was built by a stand-alone Python script
/// ("oracle.py", transcribing the ANS routines) and confirmed by the established
/// <c>validate_docbr.CNS().validate</c> (validate-docbr 2.0.1). None were produced by BrDocs.
/// </para>
/// </remarks>
public sealed class CnsTests
{
    [Theory]
    [InlineData("100000000010002")] // definitive, base 10000000001: "000" branch, DV 2
    [InlineData("123456789010000")] // definitive, base 12345678901: 11 − r = 11 → DV 0
    [InlineData("200000000050000")] // definitive, base 20000000005: DV 0
    [InlineData("271828182840001")] // definitive, base 27182818284: DV 1
    [InlineData("135792468010003")] // definitive, base 13579246801: DV 3
    [InlineData("100000000060018")] // definitive, base 10000000006: first DV 10 → "001" branch, DV 8
    [InlineData("200000000030018")] // definitive, base 20000000003: first DV 10 → "001" branch, DV 8
    public void Accepts_Definitive_Numbers(string value)
    {
        Assert.True(Cns.IsValid(value));
        Assert.True(Oracles.IsValidCns(value));
        Cns cns = Cns.Parse(value);
        Assert.True(cns.IsDefinitive);
        Assert.False(cns.IsProvisional);
        Assert.Equal(value, cns.ToString("N"));
    }

    [Theory]
    [InlineData("700000000000005")] // weighted sum 7×15 + 5 = 110 = 11 × 10
    [InlineData("712345678901236")]
    [InlineData("898765432109870")]
    [InlineData("900000000000024")] // 9×15 + 2×2 + 4 = 143 = 11 × 13
    [InlineData("911223344556674")]
    [InlineData("987654321098766")]
    public void Accepts_Provisional_Numbers(string value)
    {
        Assert.True(Cns.IsValid(value));
        Assert.True(Oracles.IsValidCns(value));
        Cns cns = Cns.Parse(value);
        Assert.True(cns.IsProvisional);
        Assert.False(cns.IsDefinitive);
        Assert.Equal(value, cns.ToString("N"));
    }

    [Theory]
    [InlineData("100000000010003")] // definitive with the last digit changed
    [InlineData("123456789010001")] // definitive with the last digit changed
    [InlineData("271828182840011")] // "001" marker on a number whose first DV was not 10
    [InlineData("100000000000023")] // starts with 1, weighted sum ≡ 0 (mod 11) but not "PIS + 000/001 + DV"
    [InlineData("123456789012348")] // starts with 1, weighted sum ≡ 0 (mod 11) but not definitive
    [InlineData("700000000000006")] // provisional with the last digit changed
    [InlineData("987654321098765")] // provisional with the last digit changed
    [InlineData("400000000000006")] // first digit 4: weighted sum ≡ 0, but 3–6 are not CNS prefixes
    [InlineData("500000000000010")] // first digit 5
    [InlineData("600000000000025")] // first digit 6
    [InlineData("000000000000132")] // first digit 0
    [InlineData("000000000000000")]
    [InlineData("111111111111111")]
    [InlineData("12345678901000")]   // 14 digits
    [InlineData("1234567890100000")] // 16 digits
    [InlineData("12345678901000A")]
    [InlineData("123_4567_8901_0000")]
    [InlineData("")]
    [InlineData("....")]
    public void Rejects_Invalid_Numbers(string value)
    {
        Assert.False(Cns.IsValid(value));
        Assert.False(Oracles.IsValidCns(value));
        Assert.False(Cns.TryParse(value, out Cns parsed));
        Assert.Equal(default, parsed);
        FormatException exception = Assert.Throws<FormatException>(() => Cns.Parse(value));
        Assert.Contains("CNS", exception.Message, StringComparison.Ordinal);
    }

    public static TheoryData<string> AllValid => new()
    {
        "100000000010002", "123456789010000", "271828182840001", "100000000060018",
        "700000000000005", "712345678901236", "898765432109870", "987654321098766",
    };

    [Theory]
    [MemberData(nameof(AllValid))]
    public void Every_Single_Digit_Substitution_Is_Detected_Except_In_The_Fifth_Digit(string value)
    {
        // In both rules the 5th digit has weight 11, so it never changes the sum modulo 11:
        // any digit there keeps the number valid (confirmed by oracle.py and validate-docbr for
        // every vector). For the provisional sum every other weight is in 1..15 but not 11, so
        // weight × delta (delta 1..9) is never a multiple of 11; for the definitive rule this loop
        // checks the remaining positions exhaustively.
        for (int position = 0; position < 15; position++)
        {
            for (char digit = '0'; digit <= '9'; digit++)
            {
                if (digit == value[position])
                {
                    continue;
                }
                string mutated = string.Concat(value.AsSpan(0, position), digit.ToString(), value.AsSpan(position + 1));
                bool expected = position == 4;
                Assert.True(expected == Cns.IsValid(mutated), $"{mutated} (position {position + 1})");
                Assert.Equal(expected, Oracles.IsValidCns(mutated));
            }
        }
    }

    [Theory]
    [InlineData("123 4567 8901 0000")]
    [InlineData("123.4567.8901.0000")]
    [InlineData("123-4567-8901-0000")]
    [InlineData(" 123456789010000 ")]
    public void Accepts_Punctuated_Input(string value)
    {
        Assert.True(Cns.IsValid(value));
        Assert.Equal(Cns.Parse("123456789010000"), Cns.Parse(value));
    }

    [Fact]
    public void Formats_As_Three_Four_Four_Four()
    {
        Cns cns = Cns.Parse("898765432109870");

        Assert.Equal("898 7654 3210 9870", cns.ToString());
        Assert.Equal("898 7654 3210 9870", cns.ToString("G"));
        Assert.Equal("898 7654 3210 9870", cns.ToString(null));
        Assert.Equal("898765432109870", cns.ToString("N"));
        Assert.Equal("898765432109870", cns.ToString("n"));
        Assert.Throws<FormatException>(() => cns.ToString("X"));

        Span<char> buffer = stackalloc char[18];
        Assert.True(cns.TryFormat(buffer, out int written, "G", null));
        Assert.Equal("898 7654 3210 9870", buffer[..written].ToString());
        Assert.False(cns.TryFormat(buffer[..17], out written, "G", null));
        Assert.Equal(0, written);
        Assert.True(cns.TryFormat(buffer[..15], out written, "N", null));
        Assert.Equal(15, written);
    }

    [Fact]
    public void Default_Value_Is_Invalid_And_Neither_Kind()
    {
        Cns cns = default;

        Assert.Equal("000 0000 0000 0000", cns.ToString());
        Assert.False(Cns.IsValid(cns.ToString()));
        Assert.False(cns.IsDefinitive);
        Assert.False(cns.IsProvisional);
    }

    [Fact]
    public void Parsable_Interfaces_Round_Trip()
    {
        Cns cns = ParsableHelpers.ParseViaSpanParsable<Cns>("700000000000005".AsSpan(), null);
        Assert.Equal(cns, ParsableHelpers.ParseViaParsable<Cns>(cns.ToString(), null));
        Assert.False(ParsableHelpers.TryParseViaParsable<Cns>(null, null, out _));
        Assert.Throws<ArgumentNullException>(() => Cns.Parse(null!));
    }

    [Fact]
    public void Generators_Produce_Numbers_The_Oracle_Accepts()
    {
        var random = new Random(20261203);
        for (int i = 0; i < 500; i++)
        {
            Cns definitive = Cns.Generate(random);
            Assert.True(definitive.IsDefinitive);
            Assert.True(Oracles.IsValidCns(definitive.ToString("N")), definitive.ToString());

            Cns provisional = Cns.GenerateProvisional(random);
            Assert.True(provisional.IsProvisional);
            Assert.True(Oracles.IsValidCns(provisional.ToString("N")), provisional.ToString());
            Assert.Equal(provisional, Cns.Parse(provisional.ToString()));
        }
    }
}
