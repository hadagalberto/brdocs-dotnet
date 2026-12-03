using System.Globalization;
using Xunit;

namespace BrDocs.Tests;

/// <summary>
/// DF-e access key (chave de acesso) vectors.
/// </summary>
/// <remarks>
/// <para>
/// Sources: the NF-e Manual de Orientação do Contribuinte (MOC 7.00, Visão Geral, November 2020,
/// items 2.2.6.1 and 2.2.6.2 — downloaded from the Portal Nacional da NF-e,
/// https://www.nfe.fazenda.gov.br/portal/listaConteudo.aspx?tipoConteudo=ndIjl+iEFdE=) and the
/// Nota Técnica Conjunta 2025.001 "CNPJ Alfanumérico" v1.00 of 25 April 2025 (ENCAT), item 5
/// "Chave de Acesso do Documento Fiscal Eletrônico".
/// </para>
/// <para>
/// Only the MOC vector is official. Every other key is synthetic: its issuer is the synthetic
/// CNPJ 11.222.333/0001-81, the RFB alphanumeric example 12.ABC.345/01DE-35 or the synthetic CPF
/// 111.444.777-35 (all three verified with validate-docbr 2.0.1 and an independent script), and
/// its cDV was computed by two independent oracles that agree: a stand-alone Python script
/// implementing the MOC rule ("oracle.py") and the established erpbrasil.base 2.5.1 library
/// (<c>erpbrasil.base.misc.modulo11</c> plus <c>ChaveDFe(chave, validar=True)</c>), which already
/// implements the NT Conjunta 2025.001 ASCII − 48 rule. None of the values were produced by
/// BrDocs.
/// </para>
/// </remarks>
public sealed class ChaveAcessoTests
{
    // MOC 7.00, item 2.2.6.2 worked example: weighted sum 644, 644 % 11 = 6, DV = 11 − 6 = 5.
    private const string MocExample = "52060433009911002506550120000007800267301615";

    // Synthetic, NFC-e, SP. oracle.py + erpbrasil.base: remainder 8, DV 3.
    private const string NfceSp = "35260711222333000181650010000001231402819373";

    // Synthetic, CT-e, RS. oracle.py + erpbrasil.base: remainder 5, DV 6.
    private const string CteRs = "43251211222333000181570000009876541509173626";

    // Synthetic, CT-e OS, RJ. oracle.py + erpbrasil.base: remainder 5, DV 6.
    private const string CteOsRj = "33260911222333000181670010000000151817263546";

    // Synthetic, MDF-e, MG, alphanumeric CNPJ. oracle.py + erpbrasil.base: remainder 0, DV 0.
    private const string MdfeMgAlpha = "31260812ABC34501DE35580020000048211730192840";

    // Synthetic, NF-e, DF, alphanumeric CNPJ. oracle.py + erpbrasil.base: remainder 9, DV 2.
    private const string NfeDfAlpha = "53261012ABC34501DE35550010000000011647382912";

    // Synthetic, NF-e, BA, CPF issuer ("000" + 111.444.777-35), série 920 (MOC Tabela 2-4: CPF
    // issuers using their own application). oracle.py + erpbrasil.base: remainder 4, DV 7.
    private const string NfeBaCpf = "29261100011144477735559200000000771192837467";

    // Synthetic, NF-e, PR. oracle.py + erpbrasil.base: remainder 1, DV 0.
    private const string NfePrRemainderOne = "41260311222333000181550030000010011314159350";

    // Synthetic, CT-e OS, RJ, CPF issuer. oracle.py only: remainder 10, DV 1. erpbrasil.base
    // rejects it because it looks for a CPF issuer only in NF-e/NFC-e keys with the CPF série
    // ranges; the NT Conjunta 2025.001 (item 5) notes that "em alguns DFe nessas posições poderá
    // existir CPF", and BrDocs accepts "000" + a valid CPF for every model. This vector therefore
    // pins a documented BrDocs leniency; it is not backed by an independent validator.
    private const string CteOsRjCpf = "33260900011144477735670010000000151817263541";

    public static TheoryData<string, Uf, int, int, ModeloDfe, int, int, int, int, int> KnownKeys => new()
    {
        { MocExample, Uf.GO, 2006, 4, ModeloDfe.Nfe, 12, 780, 0, 26730161, 5 },
        { NfceSp, Uf.SP, 2026, 7, ModeloDfe.Nfce, 1, 123, 1, 40281937, 3 },
        { CteRs, Uf.RS, 2025, 12, ModeloDfe.Cte, 0, 987654, 1, 50917362, 6 },
        { CteOsRj, Uf.RJ, 2026, 9, ModeloDfe.CteOs, 1, 15, 1, 81726354, 6 },
        { MdfeMgAlpha, Uf.MG, 2026, 8, ModeloDfe.Mdfe, 2, 4821, 1, 73019284, 0 },
        { NfeDfAlpha, Uf.DF, 2026, 10, ModeloDfe.Nfe, 1, 1, 1, 64738291, 2 },
        { NfeBaCpf, Uf.BA, 2026, 11, ModeloDfe.Nfe, 920, 77, 1, 19283746, 7 },
        { NfePrRemainderOne, Uf.PR, 2026, 3, ModeloDfe.Nfe, 3, 1001, 1, 31415935, 0 },
        { CteOsRjCpf, Uf.RJ, 2026, 9, ModeloDfe.CteOs, 1, 15, 1, 81726354, 1 },
    };

    [Theory]
    [MemberData(nameof(KnownKeys))]
    public void Parse_Exposes_Every_Field_Of_Known_Keys(
        string key, Uf uf, int year, int month, ModeloDfe modelo, int serie, int numero, int tipoEmissao,
        int codigoNumerico, int checkDigit)
    {
        Assert.True(ChaveAcesso.IsValid(key));
        Assert.True(Oracles.IsValidChaveAcesso(key));
        ChaveAcesso chave = ChaveAcesso.Parse(key);

        Assert.Equal(uf, chave.Uf);
        Assert.Equal(new DateOnly(year, month, 1), chave.Emissao);
        Assert.Equal(modelo, chave.Modelo);
        Assert.Equal(serie, chave.Serie);
        Assert.Equal(numero, chave.Numero);
        Assert.Equal(tipoEmissao, chave.TipoEmissao);
        Assert.Equal(codigoNumerico, chave.CodigoNumerico);
        Assert.Equal(checkDigit, chave.CheckDigit);
        Assert.Equal(key[6..20], chave.IssuerDocument);
        Assert.Equal(key, chave.ToString("N"));
    }

    [Fact]
    public void Moc_Example_Has_The_Documented_Weighted_Sum_And_Dv()
    {
        // MOC 7.00 item 2.2.6.2: "Somatória das ponderações = 644", "644 / 11 = 58 restando 6",
        // "DV = 11 - 6 = 5". The oracle reproduces the printed arithmetic; the library agrees.
        Assert.Equal(6, Oracles.ChaveAcessoRemainder(MocExample[..43]));
        Assert.Equal(5, Oracles.ChaveAcessoDv(MocExample[..43]));
        ChaveAcesso chave = ChaveAcesso.Parse(MocExample);
        Assert.Equal(5, chave.CheckDigit);
        Assert.True(chave.TryGetCnpj(out Cnpj cnpj));
        Assert.Equal("33.009.911/0025-06", cnpj.ToString());
        Assert.False(chave.TryGetCpf(out _));
        Assert.False(chave.IsAlphanumeric);
    }

    [Fact]
    public void Formats_In_Eleven_Groups_Of_Four_Like_The_Danfe()
    {
        ChaveAcesso chave = ChaveAcesso.Parse(MocExample);

        Assert.Equal("5206 0433 0099 1100 2506 5501 2000 0007 8002 6730 1615", chave.ToString());
        Assert.Equal("5206 0433 0099 1100 2506 5501 2000 0007 8002 6730 1615", chave.ToString("G"));
        Assert.Equal("5206 0433 0099 1100 2506 5501 2000 0007 8002 6730 1615", chave.ToString(null));
        Assert.Equal("5206 0433 0099 1100 2506 5501 2000 0007 8002 6730 1615", chave.ToString("g"));
        Assert.Equal(MocExample, chave.ToString("N"));
        Assert.Equal(MocExample, chave.ToString("n"));
        Assert.Equal("3126 0812 ABC3 4501 DE35 5800 2000 0048 2117 3019 2840", ChaveAcesso.Parse(MdfeMgAlpha).ToString());
        Assert.Throws<FormatException>(() => chave.ToString("X"));
        Assert.Throws<FormatException>(() => chave.ToString("GG"));
    }

    [Fact]
    public void TryFormat_Writes_Both_Styles_And_Reports_Short_Buffers()
    {
        ChaveAcesso chave = ChaveAcesso.Parse(NfceSp);
        Span<char> buffer = stackalloc char[54];

        Assert.True(chave.TryFormat(buffer, out int written, "G", null));
        Assert.Equal(54, written);
        Assert.Equal("3526 0711 2223 3300 0181 6500 1000 0001 2314 0281 9373", buffer[..written].ToString());

        Assert.True(chave.TryFormat(buffer, out written, "N", null));
        Assert.Equal(44, written);
        Assert.Equal(NfceSp, buffer[..written].ToString());

        Assert.False(chave.TryFormat(buffer[..53], out written, "G", null));
        Assert.Equal(0, written);
        Assert.False(chave.TryFormat(buffer[..43], out written, "N", null));
        Assert.Equal(0, written);
    }

    [Theory]
    [InlineData("5206 0433 0099 1100 2506 5501 2000 0007 8002 6730 1615")] // DANFE presentation
    [InlineData("52.0604.33009911002506.55.012.000000780.0.26730161-5")]
    [InlineData(" 52060433009911002506550120000007800267301615 ")]
    [InlineData("5206/0433/0099/1100/2506/5501/2000/0007/8002/6730/1615")]
    public void Accepts_Punctuated_Input(string value)
    {
        Assert.True(ChaveAcesso.IsValid(value));
        Assert.Equal(ChaveAcesso.Parse(MocExample), ChaveAcesso.Parse(value));
    }

    [Fact]
    public void Alphanumeric_Issuer_Is_Exposed_And_Lowercase_Is_Normalized()
    {
        ChaveAcesso chave = ChaveAcesso.Parse(MdfeMgAlpha.ToLowerInvariant());

        Assert.Equal(ChaveAcesso.Parse(MdfeMgAlpha), chave);
        Assert.True(chave.IsAlphanumeric);
        Assert.Equal("12ABC34501DE35", chave.IssuerDocument);
        Assert.True(chave.TryGetCnpj(out Cnpj cnpj));
        Assert.Equal(Cnpj.Parse("12.ABC.345/01DE-35"), cnpj);
        Assert.True(cnpj.IsAlphanumeric);
        Assert.False(chave.TryGetCpf(out _));
        Assert.Equal(MdfeMgAlpha, chave.ToString("N"));
    }

    [Fact]
    public void Cpf_Issuer_Is_Exposed()
    {
        ChaveAcesso chave = ChaveAcesso.Parse(NfeBaCpf);

        Assert.Equal("00011144477735", chave.IssuerDocument);
        Assert.True(chave.TryGetCpf(out Cpf cpf));
        Assert.Equal(Cpf.Parse("111.444.777-35"), cpf);
        Assert.False(chave.TryGetCnpj(out _), "00011144477735 is not a valid CNPJ");
        Assert.False(chave.IsAlphanumeric);
        Assert.Equal(920, chave.Serie);
    }

    [Theory]
    // Each base changes one field of a valid key; the test appends the DV computed by the
    // test oracle, so only the structural rule under test can reject the key.
    [InlineData("1006043300991100250655012000000780026730161")] // cUF 10 does not exist
    [InlineData("0006043300991100250655012000000780026730161")] // cUF 00
    [InlineData("9906043300991100250655012000000780026730161")] // cUF 99
    [InlineData("5206003300991100250655012000000780026730161")] // month 00
    [InlineData("5206133300991100250655012000000780026730161")] // month 13
    [InlineData("5206043300991100250659012000000780026730161")] // model 59 (CF-e SAT) is not supported
    [InlineData("5206043300991100250663012000000780026730161")] // model 63 (BP-e) is not supported
    [InlineData("520604330099I100250655012000000780026730161")] // letter that breaks the issuer CNPJ
    [InlineData("3526070000000000000065001000000123140281937")] // issuer 00000000000000: neither CNPJ nor CPF
    [InlineData("3526070001111111111165001000000123140281937")] // issuer "000" + an all-same CPF
    public void Rejects_Structural_Violations_Even_With_A_Matching_Dv(string base43)
    {
        Assert.Equal(43, base43.Length);
        string key = base43 + Oracles.ChaveAcessoDv(base43).ToString(CultureInfo.InvariantCulture);

        Assert.False(ChaveAcesso.IsValid(key), key);
        Assert.False(Oracles.IsValidChaveAcesso(key));
        Assert.False(ChaveAcesso.TryParse(key, out _));
    }

    [Theory]
    [InlineData("52060433009911002506550120000007800267301614")] // MOC example with DV 4
    [InlineData("52060433009911002506550120000007800267301616")] // MOC example with DV 6
    [InlineData("52060433009911002506550120000007800267301605")] // cNF changed, DV kept
    [InlineData("A2060433009911002506550120000007800267301615")] // letter outside the CNPJ base
    [InlineData("31260812ABC34501DE3558002000004821173019284A")] // letter as DV
    [InlineData("31260812ABC34501DEA5580020000048211730192840")] // letter in a CNPJ DV position
    [InlineData("5206043300991100250655012000000780026730161")]   // 43 characters
    [InlineData("520604330099110025065501200000078002673016150")] // 45 characters
    [InlineData("52060433009911002506550120000007800267301615_")] // illegal character
    [InlineData("NFe52060433009911002506550120000007800267301615")] // XML Id prefix
    [InlineData("5206-0433-0099-1100-2506-5501-2000-0007-8002-6730-1615\n")] // newline is not ignored
    [InlineData("")]
    [InlineData("....")]
    public void Rejects_Invalid_Keys(string value)
    {
        Assert.False(ChaveAcesso.IsValid(value));
        Assert.False(Oracles.IsValidChaveAcesso(value));
        Assert.False(ChaveAcesso.TryParse(value, out ChaveAcesso parsed));
        Assert.Equal(default, parsed);
        FormatException exception = Assert.Throws<FormatException>(() => ChaveAcesso.Parse(value));
        Assert.Contains("access key", exception.Message, StringComparison.Ordinal);
    }

    public static TheoryData<string> KeysWithNonZeroDv => new()
    {
        MocExample, NfceSp, CteRs, CteOsRj, NfeDfAlpha, NfeBaCpf, CteOsRjCpf,
    };

    [Theory]
    [MemberData(nameof(KeysWithNonZeroDv))]
    public void Every_Single_Digit_Substitution_Is_Detected_When_The_Dv_Is_Not_Zero(string key)
    {
        // Weights 2–9 times deltas 1–9 are never a multiple of 11 (11 is prime and both factors are
        // smaller), so a substitution always changes the remainder. With a remainder in 2..10 the
        // DV 11 − r is injective and no other remainder gives the same DV, hence every change of
        // one digit to another digit — DV position included — is rejected. (Remainders 0 and 1
        // share DV 0, see the test below.)
        Assert.NotEqual(0, ChaveAcesso.Parse(key).CheckDigit);
        for (int position = 0; position < 44; position++)
        {
            if (!char.IsAsciiDigit(key[position]))
            {
                continue;
            }
            for (char digit = '0'; digit <= '9'; digit++)
            {
                if (digit == key[position])
                {
                    continue;
                }
                string mutated = string.Concat(key.AsSpan(0, position), digit.ToString(), key.AsSpan(position + 1));
                Assert.False(ChaveAcesso.IsValid(mutated), $"{mutated} (position {position + 1}) must be rejected");
                Assert.False(Oracles.IsValidChaveAcesso(mutated));
            }
        }
    }

    [Fact]
    public void Known_Collisions_Of_The_Official_Dv_Rule_Are_Accepted()
    {
        // Both mutations of the MDF-e vector (remainder 0, DV 0) keep the key valid. They were
        // found by exhaustively mutating the key with oracle.py and are accepted by
        // erpbrasil.base 2.5.1 too: they are properties of the official algorithm, not BrDocs bugs.

        // Model 58 → 55 (position 22, weight 7 × delta 3 = 21 ≡ 10): the remainder moves from 0 to
        // 1, and remainders 0 and 1 both give DV 0.
        const string modelChanged = "31260812ABC34501DE35550020000048211730192840";
        Assert.True(ChaveAcesso.IsValid(modelChanged));
        Assert.True(Oracles.IsValidChaveAcesso(modelChanged));
        Assert.Equal(1, Oracles.ChaveAcessoRemainder(modelChanged[..43]));

        // 'A' (17) → '6' (6) in the CNPJ base: the delta 11 changes neither the key DV nor the
        // CNPJ DVs (the CNPJ 126BC34501DE35 is valid as well).
        const string letterSwapped = "312608126BC34501DE35580020000048211730192840";
        Assert.True(ChaveAcesso.IsValid(letterSwapped));
        Assert.True(Oracles.IsValidChaveAcesso(letterSwapped));
        Assert.True(Cnpj.IsValid("126BC34501DE35"));
    }

    [Fact]
    public void Default_Value_Is_Invalid_But_Formats()
    {
        ChaveAcesso chave = default;

        Assert.Equal(new string('0', 44), chave.ToString("N"));
        Assert.False(ChaveAcesso.IsValid(chave.ToString()));
        Assert.Equal(new DateOnly(2000, 1, 1), chave.Emissao);
        Assert.False(chave.TryGetCnpj(out _));
        Assert.False(chave.TryGetCpf(out _));
    }

    [Fact]
    public void Parsable_Interfaces_Round_Trip()
    {
        ChaveAcesso chave = ParsableHelpers.ParseViaSpanParsable<ChaveAcesso>(MocExample.AsSpan(), null);
        Assert.Equal(ChaveAcesso.Parse(MocExample), chave);
        Assert.Equal(chave, ParsableHelpers.ParseViaParsable<ChaveAcesso>(chave.ToString(), null));
        Assert.False(ParsableHelpers.TryParseViaParsable<ChaveAcesso>(null, null, out _));
        Assert.True(ParsableHelpers.TryParseViaSpanParsable<ChaveAcesso>(NfceSp.AsSpan(), null, out ChaveAcesso other));
        Assert.NotEqual(chave, other);
        Assert.Throws<ArgumentNullException>(() => ChaveAcesso.Parse(null!));
    }

    [Fact]
    public void Generate_Produces_Keys_The_Oracle_Accepts()
    {
        var random = new Random(20261203);
        for (int i = 0; i < 500; i++)
        {
            ChaveAcesso chave = ChaveAcesso.Generate(random);
            string key = chave.ToString("N");
            Assert.True(Oracles.IsValidChaveAcesso(key), key);
            Assert.Equal(chave, ChaveAcesso.Parse(chave.ToString()));
            Assert.True(chave.TryGetCnpj(out _));
            Assert.Equal(1, chave.TipoEmissao);
        }
    }
}
