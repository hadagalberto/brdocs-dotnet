using Xunit;

namespace BrDocs.Tests;

/// <summary>
/// The <see cref="Uf"/> enum. Expected codes come from the IBGE UF table (also the cUF table of
/// the NF-e Manual de Orientação do Contribuinte), not from the library.
/// </summary>
public sealed class UfTests
{
    [Theory]
    [InlineData("RO", 11)]
    [InlineData("AC", 12)]
    [InlineData("AM", 13)]
    [InlineData("RR", 14)]
    [InlineData("PA", 15)]
    [InlineData("AP", 16)]
    [InlineData("TO", 17)]
    [InlineData("MA", 21)]
    [InlineData("PI", 22)]
    [InlineData("CE", 23)]
    [InlineData("RN", 24)]
    [InlineData("PB", 25)]
    [InlineData("PE", 26)]
    [InlineData("AL", 27)]
    [InlineData("SE", 28)]
    [InlineData("BA", 29)]
    [InlineData("MG", 31)]
    [InlineData("ES", 32)]
    [InlineData("RJ", 33)]
    [InlineData("SP", 35)]
    [InlineData("PR", 41)]
    [InlineData("SC", 42)]
    [InlineData("RS", 43)]
    [InlineData("MS", 50)]
    [InlineData("MT", 51)]
    [InlineData("GO", 52)]
    [InlineData("DF", 53)]
    public void Abbreviation_And_Ibge_Code_Agree(string abbreviation, int ibge)
    {
        Assert.True(UfExtensions.TryParseAbbreviation(abbreviation.ToLowerInvariant(), out Uf parsed));
        Assert.Equal(ibge, (int)parsed);
        Assert.True(UfExtensions.TryFromIbgeCode(ibge, out Uf fromCode));
        Assert.Equal(parsed, fromCode);
        Assert.Equal(abbreviation, parsed.ToAbbreviation());
        Assert.True(parsed.IsDefined());
    }

    [Theory]
    [InlineData("")]
    [InlineData("S")]
    [InlineData("SPX")]
    [InlineData("XX")]
    [InlineData("1A")]
    public void Unknown_Abbreviations_Are_Rejected(string value)
        => Assert.False(UfExtensions.TryParseAbbreviation(value, out _));

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(30)]
    [InlineData(34)]
    [InlineData(54)]
    public void Unknown_Ibge_Codes_Are_Rejected(int code)
    {
        Assert.False(UfExtensions.TryFromIbgeCode(code, out _));
        Assert.False(((Uf)code).IsDefined());
        Assert.Throws<ArgumentOutOfRangeException>(() => ((Uf)code).ToAbbreviation());
    }
}
