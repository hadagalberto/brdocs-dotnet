using DocumentValidator;
using Xunit;

namespace BrDocs.Tests;

/// <summary>
/// Differential tests against DocsBRValidator 1.4.2 (<c>DocumentValidator.InscricaoEstadualValidation</c>),
/// an independent implementation of the per-UF Inscrição Estadual rules. Both libraries must agree
/// on every vector of <see cref="InscricaoEstadualTests"/>, except for the disagreements listed in
/// <see cref="s_disagreements"/>, where the cited SINTEGRA/SEFAZ source decides and BrDocs follows it
/// (the TO 9-digit form is the one exception without a published source; see its entry).
/// </summary>
/// <remarks>
/// DocsBRValidator keeps the accepted lengths in a static mutable field, so its calls are not
/// thread-safe; test parallelization is disabled for this assembly (TestAssemblyInfo.cs).
/// </remarks>
public sealed class InscricaoEstadualDifferentialTests
{
    /// <summary>
    /// Vectors on which DocsBRValidator 1.4.2 differs from BrDocs, with the reason. In every case
    /// DocsBRValidator rejects a value that BrDocs accepts; all but the TO 9-digit form are backed by
    /// the cited source.
    /// </summary>
    private static readonly Dictionary<string, string> s_disagreements = new()
    {
        // SEFAZ-GO roteiro (https://goias.gov.br/economia/?p=28618): "Quando a inscrição for
        // 11094402 o dígito verificador pode ser zero (0) e pode ser um (1)". DocsBRValidator
        // only accepts the DV of the general rule (0).
        ["GO 110944021"] = "DocsBRValidator lacks the SEFAZ-GO 11094402 exception",
        // cad_MS.html: "Os dois primeiros dígitos serão sempre representados pelos números 28 ou
        // 50". DocsBRValidator only accepts the prefix 28.
        ["MS 501234560"] = "DocsBRValidator only accepts the MS prefix 28",
        // cad_PA.html lists the prefixes 15 and 75-79 and works the example 75000002-3.
        // DocsBRValidator only accepts the prefix 15.
        ["PA 750000023"] = "DocsBRValidator only accepts the PA prefix 15",
        // cad_PE.html: the legacy CACEPE number has 13 digits plus ONE DV (weights 5,4,3,2,1,9..2,
        // 11 - r minus 10 when above 9), worked example 18.1.001.0000004-9. DocsBRValidator
        // applies the eFisco two-DV rule to 14-digit numbers.
        ["PE 18100100000049"] = "DocsBRValidator applies the eFisco rule to the 14-digit CACEPE number",
        // cad_RR.html lists 24003429-0 among "inscrições com dígito válido"
        // (2x1+4x2+0x3+0x4+3x5+4x6+2x7+9x8 = 135, 135 mod 9 = 0). DocsBRValidator rejects it
        // (observed; it accepts the other nine listed numbers).
        ["RR 240034290"] = "DocsBRValidator's mod-9 rule differs from cad_RR.html for this listed number",
        // TO 9-digit form (the 11-digit number without the type digits). DocsBRValidator only
        // accepts 11 digits. No SEFAZ page for the 9-digit form was found; BrDocs accepts it
        // because the DV formula does not involve the removed digits (see InscricaoEstadualTests).
        ["TO 290227836"] = "DocsBRValidator only accepts the 11-digit TO form",
    };

    [Theory]
    [MemberData(nameof(InscricaoEstadualTests.ValidVectors), MemberType = typeof(InscricaoEstadualTests))]
    public void Valid_Vectors_Agree_With_DocsBRValidator_Or_Follow_Sefaz(Uf uf, string value, string origin)
    {
        _ = origin;
        Assert.True(InscricaoEstadual.IsValid(value, uf));
        bool docsBr = InscricaoEstadualValidation.Validate(ToDocsBr(value, uf), uf.ToAbbreviation());
        if (s_disagreements.ContainsKey($"{uf} {value}"))
        {
            // Documented disagreement: DocsBRValidator rejects, BrDocs follows the SEFAZ source.
            Assert.False(docsBr);
        }
        else
        {
            Assert.True(docsBr, $"DocsBRValidator rejects {uf} {value}");
        }
    }

    [Theory]
    [MemberData(nameof(InscricaoEstadualTests.InvalidVectors), MemberType = typeof(InscricaoEstadualTests))]
    public void Invalid_Vectors_Agree_With_DocsBRValidator(Uf uf, string value)
    {
        Assert.False(InscricaoEstadual.IsValid(value, uf));
        Assert.False(InscricaoEstadualValidation.Validate(ToDocsBr(value, uf), uf.ToAbbreviation()));
    }

    [Fact]
    public void Every_Documented_Disagreement_Is_A_Valid_Vector()
    {
        var keys = InscricaoEstadualTests.ValidVectors.Select(row => $"{(Uf)row[0]} {row[1]}").ToHashSet(StringComparer.Ordinal);
        foreach (string key in s_disagreements.Keys)
        {
            Assert.Contains(key, keys);
        }
    }

    // DocsBRValidator marks SP rural producer numbers with an "R" prefix instead of the "P" of the
    // SEFAZ-SP roteiro; the digits and the DV rule are the same.
    private static string ToDocsBr(string value, Uf uf) =>
        uf == Uf.SP && value.StartsWith('P') ? string.Concat("R", value.AsSpan(1)) : value;
}
