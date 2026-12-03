using System.Globalization;
using Xunit;

namespace BrDocs.Tests;

/// <summary>
/// Inscrição Estadual tests. Every expected value comes from an official source — the SINTEGRA
/// "roteiro de crítica da inscrição estadual" of each UF (linked from
/// http://www.sintegra.gov.br/insc_est.html) or the SEFAZ-GO roteiro — or, where the source
/// publishes fewer than two worked examples, from a hand derivation whose arithmetic is written
/// next to the vector. No expected value was produced by BrDocs itself.
/// </summary>
public sealed class InscricaoEstadualTests
{
    /// <summary>Valid vectors: (UF, value, origin). Origin "published" or "hand".</summary>
    public static readonly TheoryData<Uf, string, string> ValidVectors = new()
    {
        // AC — Sintegra cad_AC.html worked example "01.004.823/001-12".
        { Uf.AC, "0100482300112", "published" },
        // AC — hand: base 01234567890; D1: 0x4+1x3+2x2+3x9+4x8+5x7+6x6+7x5+8x4+9x3+0x2 = 231,
        // 231 mod 11 = 0 -> 0; D2: 0x5+1x4+2x3+3x2+4x9+5x8+6x7+7x6+8x5+9x4+0x3+0x2 = 252,
        // 252 mod 11 = 10 -> 11-10 = 1.
        { Uf.AC, "0123456789001", "hand" },

        // AL — Sintegra cad_AL.html worked example 24000004D, D = 8.
        { Uf.AL, "240000048", "published" },
        // AL — hand: 2x9+4x8+3x7+1x6+2x5+3x4+4x3+5x2 = 121; 121x10 = 1210; 1210 mod 11 = 0 -> DV 0.
        { Uf.AL, "243123450", "hand" },

        // AM — cad_AM.html publishes the formula and the mask 99.999.999-9 but no worked example.
        // hand: 0x9+4x8+1x7+2x6+3x5+4x4+5x3+6x2 = 109; 109 mod 11 = 10 -> 11-10 = 1.
        { Uf.AM, "041234561", "hand" },
        // AM — hand: 0x9+4x8+9x7+8x6+7x5+6x4+5x3+4x2 = 225; 225 mod 11 = 5 -> 11-5 = 6.
        { Uf.AM, "049876546", "hand" },

        // AP — Sintegra cad_AP.html worked example 030123459 (range 1: p = 5, d = 0).
        { Uf.AP, "030123459", "published" },
        // AP — hand, range 2 (03017001..03019022: p = 9, d = 1): 9 + 0x9+3x8+0x7+1x6+8x5+0x4+0x3+0x2
        // = 79; 79 mod 11 = 2 -> 11-2 = 9.
        { Uf.AP, "030180009", "hand" },
        // AP — hand, range 2 with 11 - r = 11 -> DV = d = 1: 9 + 0x9+3x8+0x7+1x6+7x5+0x4+0x3+7x2 = 88;
        // 88 mod 11 = 0 -> 11 -> d = 1.
        { Uf.AP, "030170071", "hand" },
        // AP — hand, range 3 (from 03019023: p = 0, d = 0): 0x9+3x8+0x7+2x6+0x5+0x4+0x3+0x2 = 36;
        // 36 mod 11 = 3 -> 11-3 = 8.
        { Uf.AP, "030200008", "hand" },

        // BA — Sintegra cad_BA.html worked examples: 8 digits mod 10 "123456-63", 8 digits mod 11
        // "612345-57", 9 digits mod 10 "1000003-06".
        { Uf.BA, "12345663", "published" },
        { Uf.BA, "61234557", "published" },
        { Uf.BA, "100000306", "published" },
        // BA — hand, 9 digits with 2nd digit 7 -> mod 11 (cad_BA.html §2 item 2).
        // 2nd DV: 1x8+7x7+9x6+0x5+0x4+0x3+0x2 = 111; 111 mod 11 = 1 -> 0.
        // 1st DV: 1x9+7x8+9x7+0x6+0x5+0x4+0x3+0x2 = 128; 128 mod 11 = 7 -> 11-7 = 4.
        { Uf.BA, "179000040", "hand" },

        // CE — Sintegra cad_CE.html worked example CGF 06000001-5.
        { Uf.CE, "060000015", "published" },
        // CE — hand: 0x9+6x8+1x7+2x6+3x5+4x4+5x3+6x2 = 125; 125 mod 11 = 4 -> 11-4 = 7.
        { Uf.CE, "061234567", "hand" },

        // DF — Sintegra cad_DF.html (images df1t.gif/df2t.gif) worked example 073 00001 001-09.
        { Uf.DF, "0730000100109", "published" },
        // DF — hand: D1: 0x4+7x3+3x2+0x9+0x8+0x7+0x6+2x5+0x4+0x3+1x2 = 39; 39 mod 11 = 6 -> 5;
        // D2: 0x5+7x4+3x3+0x2+0x9+0x8+0x7+2x6+0x5+0x4+1x3+5x2 = 62; 62 mod 11 = 7 -> 4.
        { Uf.DF, "0730000200154", "hand" },

        // ES — Sintegra cad_ES.html worked example 99999999-0 (sum 396, remainder 0).
        { Uf.ES, "999999990", "published" },
        // ES — hand: 0x9+8x8+1x7+2x6+3x5+4x4+5x3+6x2 = 141; 141 mod 11 = 9 -> 11-9 = 2.
        { Uf.ES, "081234562", "hand" },

        // GO — Sintegra cad_GO.html and SEFAZ-GO roteiro (https://goias.gov.br/economia/?p=28618)
        // worked example 10.987.654-7.
        { Uf.GO, "109876547", "published" },
        // GO — SEFAZ-GO roteiro: "Quando a inscrição for 11094402 o dígito verificador pode ser
        // zero (0) e pode ser um (1)".
        { Uf.GO, "110944020", "published" },
        { Uf.GO, "110944021", "published" },
        // GO — hand, SEFAZ-GO range rule (remainder 1 inside 10103105..10119997 -> DV 1):
        // 1x9+0x8+1x7+0x6+3x5+1x4+0x3+5x2 = 45; 45 mod 11 = 1 and 10103105 is in range -> 1.
        { Uf.GO, "101031051", "hand" },

        // MA — Sintegra cad_MA.html worked example 120000385.
        { Uf.MA, "120000385", "published" },
        // MA — hand: 1x9+2x8+3x7+4x6+5x5+6x4+7x3+8x2 = 156; 156 mod 11 = 2 -> 11-2 = 9.
        { Uf.MA, "123456789", "hand" },

        // MG — Sintegra cad_MG.html worked example 062.307.904/0081.
        { Uf.MG, "0623079040081", "published" },
        // MG — hand: D1: 433 0 12345601 x 1,2,1,2,... = 4,6,3,0,1,4,3,8,5,12,0,2; digit sum
        // 4+6+3+0+1+4+3+8+5+1+2+0+2 = 39; 40-39 = 1. D2: 4x3+3x2+3x11+1x10+2x9+3x8+4x7+5x6+6x5+0x4
        // +1x3+1x2 = 196; 196 mod 11 = 9 -> 11-9 = 2.
        { Uf.MG, "4331234560112", "hand" },

        // MS — cad_MS.html publishes the formula (prefix 28 or 50) but no worked example.
        // hand: 2x9+8x8+1x7+2x6+3x5+4x4+5x3+6x2 = 159; 159 mod 11 = 5 -> T = 6.
        { Uf.MS, "281234566", "hand" },
        // MS — hand: 5x9+0x8+1x7+2x6+3x5+4x4+5x3+6x2 = 122; 122 mod 11 = 1 -> T = 10 > 9 -> 0.
        { Uf.MS, "501234560", "hand" },

        // MT — Sintegra cad_MT.html worked example 0013000001-9.
        { Uf.MT, "00130000019", "published" },
        // MT — hand: 0x3+0x2+1x9+3x8+0x7+0x6+0x5+0x4+0x3+2x2 = 37; 37 mod 11 = 4 -> 11-4 = 7.
        { Uf.MT, "00130000027", "hand" },

        // PA — Sintegra cad_PA.html worked examples 15999999-5 and 75000002-3.
        { Uf.PA, "159999995", "published" },
        { Uf.PA, "750000023", "published" },

        // PB — Sintegra cad_PB.html worked example CGF 06000001-5.
        { Uf.PB, "060000015", "published" },
        // PB — hand: 1x9+6x8+1x7+2x6+3x5+4x4+5x3+6x2 = 134; 134 mod 11 = 2 -> 11-2 = 9.
        { Uf.PB, "161234569", "hand" },

        // PE — Sintegra cad_PE.html worked examples: eFisco 0321418-40 and CACEPE 18.1.001.0000004-9.
        { Uf.PE, "032141840", "published" },
        { Uf.PE, "18100100000049", "published" },

        // PI — Sintegra cad_PI.html worked example 012345679.
        { Uf.PI, "012345679", "published" },
        // PI — hand: 1x9+9x8+1x7+2x6+3x5+4x4+5x3+6x2 = 158; 158 mod 11 = 4 -> 11-4 = 7.
        { Uf.PI, "191234567", "hand" },

        // PR — Sintegra cad_PR.html worked example 123.45678-50.
        { Uf.PR, "1234567850", "published" },
        // PR — hand: D1: 9x3+0x2+1x7+2x6+3x5+4x4+5x3+6x2 = 104; 104 mod 11 = 5 -> 6;
        // D2: 9x4+0x3+1x2+2x7+3x6+4x5+5x4+6x3+6x2 = 140; 140 mod 11 = 8 -> 3.
        { Uf.PR, "9012345663", "hand" },

        // RJ — Sintegra cad_RJ.html (image rj.gif) example 99.999.99-3.
        { Uf.RJ, "99999993", "published" },
        // RJ — hand: 1x2+2x7+3x6+4x5+5x4+6x3+7x2 = 106; 106 mod 11 = 7 -> 11-7 = 4.
        { Uf.RJ, "12345674", "hand" },

        // RN — Sintegra cad_RN.html worked examples 20.040.040-1 (9 digits) and 20.0.040.040-0 (10 digits).
        { Uf.RN, "200400401", "published" },
        { Uf.RN, "2000400400", "published" },

        // RO — Sintegra cad_RO.html worked examples 101.62521-3 (before 01/08/2000) and 0000000062521-3.
        { Uf.RO, "101625213", "published" },
        { Uf.RO, "00000000625213", "published" },

        // RR — Sintegra cad_RR.html "Algumas inscrições com dígito válido" (all ten listed).
        { Uf.RR, "240066281", "published" },
        { Uf.RR, "240017556", "published" },
        { Uf.RR, "240034290", "published" },
        { Uf.RR, "240013603", "published" },
        { Uf.RR, "240082668", "published" },
        { Uf.RR, "240061536", "published" },
        { Uf.RR, "240073562", "published" },
        { Uf.RR, "240054674", "published" },
        { Uf.RR, "240041455", "published" },
        { Uf.RR, "240013407", "published" },

        // RS — Sintegra cad_RS.html worked example 224/3658792.
        { Uf.RS, "2243658792", "published" },
        // RS — hand: 0x2+9x9+6x8+1x7+2x6+3x5+4x4+5x3+6x2 = 206; 206 mod 11 = 8 -> 11-8 = 3.
        { Uf.RS, "0961234563", "hand" },

        // SC — Sintegra cad_SC.html worked example 251.040.852.
        { Uf.SC, "251040852", "published" },
        // SC — hand: 2x9+5x8+9x7+8x6+7x5+6x4+5x3+4x2 = 251; 251 mod 11 = 9 -> 11-9 = 2.
        { Uf.SC, "259876542", "hand" },

        // SE — Sintegra cad_SE.html worked example 27123456-3.
        { Uf.SE, "271234563", "published" },
        // SE — hand: 2x9+7x8+9x7+8x6+7x5+6x4+5x3+4x2 = 267; 267 mod 11 = 3 -> 11-3 = 8.
        { Uf.SE, "279876548", "hand" },

        // SP — Sintegra cad_SP.html worked examples 110.042.490.114 (industry/commerce) and
        // P-01100424.3/002 (rural producer; the page's last line has a typo, "P-011000424.3/002",
        // but its own arithmetic and the earlier "P-01100424.3/002" give this value).
        { Uf.SP, "110042490114", "published" },
        { Uf.SP, "P011004243002", "published" },
        // SP — hand: D1: 1x1+2x3+3x4+4x5+5x6+6x7+7x8+8x10 = 247; 247 mod 11 = 5 -> 5;
        // D2: 1x3+2x2+3x10+4x9+5x8+6x7+7x6+8x5+5x4+0x3+1x2 = 259; 259 mod 11 = 6 -> 6.
        { Uf.SP, "123456785016", "hand" },

        // TO — Sintegra cad_TO.html worked example 29 01 022783 6 (11 digits).
        { Uf.TO, "29010227836", "published" },
        // TO — 9-digit form: the same published number without the type digits "01", which the
        // roteiro excludes from the DV (the DV 6 is unchanged by construction). The 9-digit form
        // itself is not described on the SINTEGRA page.
        { Uf.TO, "290227836", "hand" },
    };

    /// <summary>
    /// Invalid vectors: single-digit mutations of the valid vectors (the DV or one base digit),
    /// each confirmed invalid by hand with the UF formula.
    /// </summary>
    public static readonly TheoryData<Uf, string> InvalidVectors = new()
    {
        { Uf.AC, "0100482300113" }, { Uf.AC, "0100582300112" },
        { Uf.AL, "240000049" }, { Uf.AL, "240001048" },
        { Uf.AM, "041234562" }, { Uf.AM, "041235561" },
        { Uf.AP, "030123450" }, { Uf.AP, "030124459" },
        { Uf.BA, "12345664" }, { Uf.BA, "12345763" }, { Uf.BA, "61234558" }, { Uf.BA, "100000307" },
        { Uf.CE, "060000016" }, { Uf.CE, "060001015" },
        { Uf.DF, "0730000100100" }, { Uf.DF, "0730100100109" },
        { Uf.ES, "999999991" }, { Uf.ES, "999990990" },
        { Uf.GO, "109876548" }, { Uf.GO, "109877547" },
        { Uf.MA, "120000386" }, { Uf.MA, "120001385" },
        { Uf.MG, "0623079040082" }, { Uf.MG, "0623179040081" },
        { Uf.MS, "281234567" }, { Uf.MS, "281235566" },
        { Uf.MT, "00130000010" }, { Uf.MT, "00131000019" },
        { Uf.PA, "159999996" }, { Uf.PA, "159990995" },
        { Uf.PB, "060000016" }, { Uf.PB, "060001015" },
        { Uf.PE, "032141841" }, { Uf.PE, "032142840" }, { Uf.PE, "18100100000040" },
        { Uf.PI, "012345670" }, { Uf.PI, "012346679" },
        { Uf.PR, "1234567851" }, { Uf.PR, "1234667850" },
        { Uf.RJ, "99999994" }, { Uf.RJ, "99999093" },
        { Uf.RN, "200400402" }, { Uf.RN, "200401401" }, { Uf.RN, "2000400401" },
        { Uf.RO, "00000000625214" }, { Uf.RO, "00001000625213" }, { Uf.RO, "101625214" },
        { Uf.RR, "240061537" }, { Uf.RR, "240062536" },
        { Uf.RS, "2243658793" }, { Uf.RS, "2243758792" },
        { Uf.SC, "251040853" }, { Uf.SC, "251041852" },
        { Uf.SE, "271234564" }, { Uf.SE, "271235563" },
        { Uf.SP, "110042490115" }, { Uf.SP, "110052490114" }, { Uf.SP, "P011004253002" },
        { Uf.TO, "29010227837" }, { Uf.TO, "29011227836" }, { Uf.TO, "290227837" },
    };

    /// <summary>
    /// Single-digit substitutions of a valid vector that the official formula cannot detect, as
    /// "index:old->new" entries. Enumerated with an independent (non-BrDocs) implementation of the
    /// SINTEGRA formulas and explained per vector. Vectors not listed have none: every
    /// single-digit substitution of them is rejected.
    /// </summary>
    private static readonly Dictionary<string, string> s_undetectedMutations = new()
    {
        // (sum × 10) mod 11 = 0 gives DV 0; a remainder of 10 also gives DV 0.
        ["AL 243123450"] = "2:3->0 3:1->3 4:2->0 5:3->6 6:4->8 7:5->0",
        // The base digits pick the p/d range, and 11 - r = 10 -> 0 / 11 -> d collide.
        ["AP 030123459"] = "2:0->7",
        ["AP 030180009"] = "2:0->6 3:1->8 4:8->0",
        ["AP 030170071"] = "2:0->9 3:1->6 4:7->1 4:7->9 5:0->8 6:0->7 7:7->1",
        // Remainder 0 gives DV 0; remainder 1 also gives DV 0.
        ["ES 999999990"] = "0:9->3 1:9->5 2:9->6 3:9->0 4:9->7 5:9->1 6:9->2 7:9->4",
        // Remainders 0 and 1 collide outside the 10103105..10119997 range; 11094402 accepts 0 and 1.
        ["GO 110944020"] = "1:1->5 2:0->3 3:9->7 4:4->6 5:4->1 6:0->7 7:2->7 8:0->1",
        ["GO 110944021"] = "0:1->2 2:0->6 3:9->5 4:4->8 5:4->9 6:0->3 7:2->1 8:1->0",
        ["GO 101031051"] = "0:1->2 2:1->7 3:0->7 4:3->7 5:1->6 6:0->3 7:5->4",
        // Remainder 1 gives DV 0; remainder 0 also gives DV 0.
        ["MS 501234560"] = "2:1->4 3:2->0 4:3->5 5:4->1 6:5->1 7:6->0",
        // (sum × 10) mod 11 = 10 gives DV 0, as does a remainder of 0.
        ["RN 2000400400"] = "2:0->4 3:0->3 4:4->2 5:0->2 6:0->8 7:4->0 8:0->5",
        // The 3-digit municipality code of the legacy RO number is not covered by the DV.
        ["RO 101625213"] = "0:1->0 0:1->2 0:1->3 0:1->4 0:1->5 0:1->6 0:1->7 0:1->8 0:1->9 1:0->1 1:0->2 1:0->3 1:0->4 1:0->5 1:0->6 1:0->7 1:0->8 1:0->9 2:1->0 2:1->2 2:1->3 2:1->4 2:1->5 2:1->6 2:1->7 2:1->8 2:1->9",
        // Mod 9 with weights 1..8: a delta of 9 at any weight, or of 3/6 at weights 3 and 6, is
        // a multiple of 9 and leaves the DV unchanged.
        ["RR 240066281"] = "2:0->3 2:0->6 2:0->9 3:0->9 5:6->0 5:6->3 5:6->9",
        ["RR 240017556"] = "2:0->3 2:0->6 2:0->9 3:0->9 5:7->1 5:7->4",
        ["RR 240034290"] = "2:0->3 2:0->6 2:0->9 3:0->9 5:4->1 5:4->7 7:9->0",
        ["RR 240013603"] = "2:0->3 2:0->6 2:0->9 3:0->9 5:3->0 5:3->6 5:3->9 7:0->9",
        ["RR 240082668"] = "2:0->3 2:0->6 2:0->9 3:0->9 5:2->5 5:2->8",
        ["RR 240061536"] = "2:0->3 2:0->6 2:0->9 3:0->9 5:1->4 5:1->7",
        ["RR 240073562"] = "2:0->3 2:0->6 2:0->9 3:0->9 5:3->0 5:3->6 5:3->9",
        ["RR 240054674"] = "2:0->3 2:0->6 2:0->9 3:0->9 5:4->1 5:4->7",
        ["RR 240041455"] = "2:0->3 2:0->6 2:0->9 3:0->9 5:1->4 5:1->7",
        ["RR 240013407"] = "2:0->3 2:0->6 2:0->9 3:0->9 5:3->0 5:3->6 5:3->9 7:0->9",
        // The last three digits of the SP rural number are not covered by the DV.
        ["SP P011004243002"] = "10:0->1 10:0->2 10:0->3 10:0->4 10:0->5 10:0->6 10:0->7 10:0->8 10:0->9 11:0->1 11:0->2 11:0->3 11:0->4 11:0->5 11:0->6 11:0->7 11:0->8 11:0->9 12:2->0 12:2->1 12:2->3 12:2->4 12:2->5 12:2->6 12:2->7 12:2->8 12:2->9",
        // The TO type digits (01/02/03/99) are excluded from the DV.
        ["TO 29010227836"] = "3:1->2 3:1->3",
    };

    [Theory]
    [MemberData(nameof(ValidVectors))]
    public void IsValid_Accepts_Valid_Vectors(Uf uf, string value, string origin)
    {
        Assert.True(InscricaoEstadual.IsValid(value, uf), $"{uf} {value} ({origin})");
        Assert.True(InscricaoEstadual.TryParse(value, uf, out InscricaoEstadual ie));
        Assert.Equal(uf, ie.Uf);
        Assert.False(ie.IsIsento);
    }

    [Theory]
    [MemberData(nameof(InvalidVectors))]
    public void IsValid_Rejects_Invalid_Vectors(Uf uf, string value)
    {
        Assert.False(InscricaoEstadual.IsValid(value, uf));
        Assert.False(InscricaoEstadual.TryParse(value, uf, out InscricaoEstadual ie));
        Assert.Equal(default, ie);
        Assert.Throws<FormatException>(() => InscricaoEstadual.Parse(value, uf));
    }

    [Fact]
    public void Every_Uf_Has_At_Least_Two_Valid_And_Two_Invalid_Vectors()
    {
        foreach (Uf uf in Enum.GetValues<Uf>())
        {
            int valid = ValidVectors.Count(row => (Uf)row[0] == uf);
            int invalid = InvalidVectors.Count(row => (Uf)row[0] == uf);
            Assert.True(valid >= 2, $"{uf}: {valid} valid vectors");
            Assert.True(invalid >= 2, $"{uf}: {invalid} invalid vectors");
        }
    }

    [Theory]
    [MemberData(nameof(ValidVectors))]
    public void Single_Digit_Substitutions_Are_Rejected_Unless_Undetectable_By_The_Official_Formula(Uf uf, string value, string origin)
    {
        _ = origin;
        string key = $"{uf} {value}";
        var undetectable = new HashSet<string>(
            s_undetectedMutations.TryGetValue(key, out string? list) ? list.Split(' ') : Array.Empty<string>(),
            StringComparer.Ordinal);
        var accepted = new List<string>();
        for (int i = 0; i < value.Length; i++)
        {
            if (!char.IsAsciiDigit(value[i]))
            {
                continue;
            }
            for (char c = '0'; c <= '9'; c++)
            {
                if (c == value[i])
                {
                    continue;
                }
                string mutated = string.Concat(value.AsSpan(0, i), c.ToString(), value.AsSpan(i + 1));
                if (InscricaoEstadual.IsValid(mutated, uf))
                {
                    accepted.Add($"{i}:{value[i]}->{c}");
                }
            }
        }
        Assert.Equal(undetectable.OrderBy(x => x, StringComparer.Ordinal), accepted.OrderBy(x => x, StringComparer.Ordinal));
    }

    [Theory]
    [MemberData(nameof(ValidVectors))]
    public void Changing_The_Dv_Alone_Is_Always_Rejected(Uf uf, string value, string origin)
    {
        _ = origin;
        // For a fixed base each formula yields exactly one DV, so every other final digit is
        // invalid — except the GO inscription 11094402, whose DV may be 0 or 1 (SEFAZ-GO).
        int last = value.Length - 1;
        for (char c = '0'; c <= '9'; c++)
        {
            if (c == value[last] || (uf == Uf.GO && value.StartsWith("11094402", StringComparison.Ordinal) && c is '0' or '1'))
            {
                continue;
            }
            string mutated = string.Concat(value.AsSpan(0, last), c.ToString());
            if (uf == Uf.SP && value[0] == 'P')
            {
                // The SP rural DV is the 10th character (counting the P), not the last one.
                mutated = string.Concat(value.AsSpan(0, 9), c.ToString(), value.AsSpan(10));
                if (c == value[9])
                {
                    continue;
                }
            }
            Assert.False(InscricaoEstadual.IsValid(mutated, uf), $"{uf} {mutated}");
        }
    }

    [Theory]
    [InlineData(Uf.AC, "0100482300112", "01.004.823/001-12")]   // cad_AC.html
    [InlineData(Uf.AL, "240000048", "240000048")]               // cad_AL.html shows no punctuation
    [InlineData(Uf.AM, "041234561", "04.123.456-1")]            // cad_AM.html mask 99.999.999-9
    [InlineData(Uf.AP, "030123459", "030123459")]
    [InlineData(Uf.BA, "12345663", "123456-63")]                // cad_BA.html
    [InlineData(Uf.BA, "100000306", "1000003-06")]
    [InlineData(Uf.CE, "060000015", "06000001-5")]
    [InlineData(Uf.DF, "0730000100109", "07300001001-09")]
    [InlineData(Uf.ES, "999999990", "999999990")]
    [InlineData(Uf.GO, "109876547", "10.987.654-7")]
    [InlineData(Uf.MA, "120000385", "120000385")]
    [InlineData(Uf.MG, "0623079040081", "062.307.904/0081")]
    [InlineData(Uf.MS, "281234566", "281234566")]
    [InlineData(Uf.MT, "00130000019", "0013000001-9")]
    [InlineData(Uf.PA, "159999995", "15999999-5")]
    [InlineData(Uf.PB, "060000015", "06000001-5")]
    [InlineData(Uf.PE, "032141840", "0321418-40")]
    [InlineData(Uf.PE, "18100100000049", "18.1.001.0000004-9")]
    [InlineData(Uf.PI, "012345679", "012345679")]
    [InlineData(Uf.PR, "1234567850", "123.45678-50")]
    [InlineData(Uf.RJ, "99999993", "99.999.99-3")]
    [InlineData(Uf.RN, "200400401", "20.040.040-1")]
    [InlineData(Uf.RN, "2000400400", "20.0.040.040-0")]
    [InlineData(Uf.RO, "101625213", "101.62521-3")]
    [InlineData(Uf.RO, "00000000625213", "0000000062521-3")]
    [InlineData(Uf.RR, "240061536", "24006153-6")]
    [InlineData(Uf.RS, "2243658792", "224/3658792")]
    [InlineData(Uf.SC, "251040852", "251.040.852")]
    [InlineData(Uf.SE, "271234563", "27123456-3")]
    [InlineData(Uf.SP, "110042490114", "110.042.490.114")]
    [InlineData(Uf.SP, "P011004243002", "P-01100424.3/002")]
    [InlineData(Uf.TO, "29010227836", "29010227836")]
    public void ToString_Uses_The_Presentation_Of_The_Uf(Uf uf, string digits, string formatted)
    {
        InscricaoEstadual ie = InscricaoEstadual.Parse(digits, uf);
        Assert.Equal(formatted, ie.ToString());
        Assert.Equal(formatted, ie.ToString("G"));
        Assert.Equal(formatted, ie.ToString(null, CultureInfo.GetCultureInfo("pt-BR")));
        Assert.Equal(digits, ie.ToString("N"));
        Assert.Equal(digits, ie.ToString("n", CultureInfo.InvariantCulture));
        // The formatted text parses back to the same value.
        Assert.Equal(ie, InscricaoEstadual.Parse(formatted, uf));
    }

    [Theory]
    [MemberData(nameof(ValidVectors))]
    public void Formatted_And_Digits_Forms_Round_Trip(Uf uf, string value, string origin)
    {
        _ = origin;
        InscricaoEstadual ie = InscricaoEstadual.Parse(value, uf);
        Assert.Equal(ie, InscricaoEstadual.Parse(ie.ToString(), uf));
        Assert.Equal(ie, InscricaoEstadual.Parse(ie.ToString("N"), uf));
        Assert.Equal(value, ie.ToString("N"));

        Span<char> buffer = stackalloc char[32];
        Assert.True(ie.TryFormat(buffer, out int written, default, null));
        Assert.Equal(ie.ToString(), buffer[..written].ToString());
        Assert.False(ie.TryFormat(buffer[..(written - 1)], out int none, default, null));
        Assert.Equal(0, none);
    }

    [Theory]
    [InlineData(Uf.SP, "p-01100424.3/002")]   // lowercase P
    [InlineData(Uf.SP, " P 011004243002")]
    [InlineData(Uf.SP, "110 042 490 114")]
    [InlineData(Uf.MG, "062.307.904/0081")]
    [InlineData(Uf.RS, "224/3658792")]
    [InlineData(Uf.AC, "01.004.823/001-12")]
    public void Punctuation_And_Spaces_Are_Ignored(Uf uf, string value)
    {
        Assert.True(InscricaoEstadual.IsValid(value, uf));
    }

    [Theory]
    [InlineData(Uf.SP, "0110042490114")]      // 13 digits
    [InlineData(Uf.SP, "11004249011")]        // 11 digits
    [InlineData(Uf.SP, "011004243002")]       // rural number without its P is an industrial number with wrong DVs
    [InlineData(Uf.SP, "01100424P3002")]      // P must be the first significant character
    [InlineData(Uf.SP, "PP011004243002")]
    [InlineData(Uf.MG, "P0623079040081")]     // P is only meaningful for SP
    [InlineData(Uf.SP, "110.042.490.114a")]
    [InlineData(Uf.SP, "110_042_490_114")]
    [InlineData(Uf.AL, "250000048")]          // AL prefix must be 24
    [InlineData(Uf.AP, "040123459")]          // AP prefix must be 03
    [InlineData(Uf.MA, "130000385")]          // MA prefix must be 12
    [InlineData(Uf.RN, "210400401")]          // RN prefix must be 20
    [InlineData(Uf.RR, "250061536")]          // RR prefix must be 24
    [InlineData(Uf.AC, "0200482300112")]      // AC prefix must be 01
    [InlineData(Uf.TO, "29040227836")]        // TO type digits must be 01, 02, 03 or 99
    [InlineData(Uf.GO, "129876547")]          // GO prefix 12 is not issued
    [InlineData(Uf.PA, "169999995")]          // PA prefix 16 is not issued
    [InlineData(Uf.MS, "291234566")]          // MS prefix must be 28 or 50
    [InlineData(Uf.PE, "0321418400")]         // 10 digits: neither eFisco nor CACEPE
    [InlineData(Uf.RO, "0000000625213")]      // 13 digits
    [InlineData(Uf.BA, "1234566")]            // 7 digits
    public void IsValid_Rejects_Wrong_Shapes_And_Prefixes(Uf uf, string value)
    {
        Assert.False(InscricaoEstadual.IsValid(value, uf));
    }

    [Theory]
    [InlineData(Uf.ES, "000000000")]
    [InlineData(Uf.CE, "000000000")]
    [InlineData(Uf.MT, "00000000000")]
    [InlineData(Uf.RJ, "00000000")]
    [InlineData(Uf.TO, "000000000")]
    [InlineData(Uf.PE, "00000000000000")]
    public void IsValid_Rejects_All_Same_Digit_Sequences(Uf uf, string value)
    {
        Assert.False(InscricaoEstadual.IsValid(value, uf));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("...")]
    [InlineData("P")]
    [InlineData("ISENTA")]
    [InlineData("123456789012345678")]
    public void IsValid_Rejects_Empty_And_Garbage(string value)
    {
        foreach (Uf uf in Enum.GetValues<Uf>())
        {
            Assert.False(InscricaoEstadual.IsValid(value, uf));
            Assert.False(InscricaoEstadual.TryParse(value, uf, out _));
        }
    }

    [Fact]
    public void A_Valid_Ie_Of_One_Uf_Is_Not_Automatically_Valid_In_Another()
    {
        Assert.True(InscricaoEstadual.IsValid("110042490114", Uf.SP));
        Assert.False(InscricaoEstadual.IsValid("110042490114", Uf.MG));
        Assert.True(InscricaoEstadual.IsValid("060000015", Uf.CE));
        Assert.True(InscricaoEstadual.IsValid("060000015", Uf.PB));   // CE and PB share the formula
        Assert.False(InscricaoEstadual.IsValid("060000015", Uf.MA));  // MA requires prefix 12
    }

    [Theory]
    [InlineData("ISENTO")]
    [InlineData("isento")]
    [InlineData("  Isento ")]
    public void Isento_Is_Parsed_For_Every_Uf_But_Rejected_By_Default_IsValid(string value)
    {
        foreach (Uf uf in Enum.GetValues<Uf>())
        {
            Assert.False(InscricaoEstadual.IsValid(value, uf));
            Assert.True(InscricaoEstadual.IsValid(value, uf, allowIsento: true));
            Assert.True(InscricaoEstadual.TryParse(value, uf, out InscricaoEstadual ie));
            Assert.True(ie.IsIsento);
            Assert.Equal(uf, ie.Uf);
            Assert.Equal("ISENTO", ie.ToString());
            Assert.Equal("ISENTO", ie.ToString("N"));
            Assert.Equal(ie, InscricaoEstadual.Parse(value, uf));
        }
    }

    [Fact]
    public void Isento_Values_Of_Different_Ufs_Are_Different()
    {
        Assert.NotEqual(InscricaoEstadual.Parse("ISENTO", Uf.SP), InscricaoEstadual.Parse("ISENTO", Uf.RJ));
        Assert.Equal(InscricaoEstadual.Parse("ISENTO", Uf.SP), InscricaoEstadual.Parse("isento", Uf.SP));
    }

    [Fact]
    public void IsValid_With_AllowIsento_Still_Validates_Numbers()
    {
        Assert.True(InscricaoEstadual.IsValid("110042490114", Uf.SP, allowIsento: true));
        Assert.False(InscricaoEstadual.IsValid("110042490115", Uf.SP, allowIsento: true));
    }

    [Fact]
    public void Undefined_Uf_Is_Rejected()
    {
        Assert.False(InscricaoEstadual.IsValid("110042490114", (Uf)0));
        Assert.False(InscricaoEstadual.IsValid("ISENTO", (Uf)99, allowIsento: true));
        Assert.False(InscricaoEstadual.TryParse("110042490114", (Uf)0, out _));
        Assert.False(InscricaoEstadual.TryParse("ISENTO", (Uf)0, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => InscricaoEstadual.Parse("110042490114", (Uf)0));
    }

    [Fact]
    public void Parse_Null_Throws_And_TryParse_Null_Returns_False()
    {
        Assert.Throws<ArgumentNullException>(() => InscricaoEstadual.Parse(null!, Uf.SP));
        Assert.False(InscricaoEstadual.TryParse((string?)null, Uf.SP, out _));
    }

    [Fact]
    public void Parse_Error_Message_Echoes_The_Value_And_The_Uf()
    {
        FormatException ex = Assert.Throws<FormatException>(() => InscricaoEstadual.Parse("110042490115", Uf.SP));
        Assert.Contains("110042490115", ex.Message, StringComparison.Ordinal);
        Assert.Contains("SP", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("X")]
    [InlineData("F")]
    [InlineData("GG")]
    public void Unknown_Format_Throws(string format)
    {
        InscricaoEstadual ie = InscricaoEstadual.Parse("110042490114", Uf.SP);
        Assert.Throws<FormatException>(() => ie.ToString(format));
        Assert.Throws<FormatException>(() => ie.TryFormat(new char[32], out _, format, null));
    }

    [Fact]
    public void Default_Value_Has_No_Digits_And_An_Undefined_Uf()
    {
        InscricaoEstadual ie = default;
        Assert.Equal((Uf)0, ie.Uf);
        Assert.False(ie.IsIsento);
        Assert.Equal(string.Empty, ie.ToString());
        Assert.Equal(string.Empty, ie.ToString("N"));
    }

    [Fact]
    public void Equality_Is_By_Value()
    {
        InscricaoEstadual a = InscricaoEstadual.Parse("110.042.490.114", Uf.SP);
        InscricaoEstadual b = InscricaoEstadual.Parse("110042490114", Uf.SP);
        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, InscricaoEstadual.Parse("123456785016", Uf.SP));
        // Same digits, different UF (CE and PB share the formula) are different registrations.
        Assert.NotEqual(InscricaoEstadual.Parse("060000015", Uf.CE), InscricaoEstadual.Parse("060000015", Uf.PB));
        // Leading zeros are significant: the RO legacy and current numbers differ.
        Assert.NotEqual(InscricaoEstadual.Parse("101625213", Uf.RO), InscricaoEstadual.Parse("00000000625213", Uf.RO));
    }

    [Fact]
    public void Formatting_Is_Culture_Invariant()
    {
        CultureInfo previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
            Assert.Equal("110.042.490.114", InscricaoEstadual.Parse("110042490114", Uf.SP).ToString());
            Assert.Equal("110.042.490.114", $"{InscricaoEstadual.Parse("110042490114", Uf.SP)}");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
