using Xunit;

namespace BrDocs.Tests;

/// <summary>The tests that flip the process-wide <see cref="BrDocsOptions"/> run alone.</summary>
[CollectionDefinition(nameof(BrDocsOptionsSerial), DisableParallelization = true)]
public sealed class BrDocsOptionsSerial
{
}

/// <summary>
/// P3-12 (LGPD): exception messages for personal identifiers mask the value unless
/// <see cref="BrDocsOptions.IncludeValuesInExceptions"/> is on. The expected masks are written
/// by hand from the rule (keep 3 leading and 2 trailing letters/digits, keep punctuation).
/// </summary>
[Collection(nameof(BrDocsOptionsSerial))]
public sealed class ExceptionPrivacyTests
{
    [Fact]
    public void Cpf_Parse_Exception_Does_Not_Contain_Full_Digits()
    {
        Assert.False(BrDocsOptions.IncludeValuesInExceptions);

        FormatException formatted = Assert.Throws<FormatException>(() => Cpf.Parse("529.982.247-26"));
        FormatException digits = Assert.Throws<FormatException>(() => Cpf.Parse("52998224726"));

        foreach (string message in new[] { formatted.Message, digits.Message })
        {
            Assert.DoesNotContain("52998224726", message, StringComparison.Ordinal);
            Assert.DoesNotContain("529.982.247-26", message, StringComparison.Ordinal);
            Assert.Contains("is not a valid CPF", message, StringComparison.Ordinal);
        }
        Assert.Equal("'529.***.***-26' is not a valid CPF.", formatted.Message);
        Assert.Equal("'529******26' is not a valid CPF.", digits.Message);
    }

    [Fact]
    public void Cpf_Parse_Exception_Contains_The_Value_When_Opted_In()
    {
        try
        {
            BrDocsOptions.IncludeValuesInExceptions = true;
            FormatException ex = Assert.Throws<FormatException>(() => Cpf.Parse("529.982.247-26"));
            Assert.Equal("'529.982.247-26' is not a valid CPF.", ex.Message);
        }
        finally
        {
            BrDocsOptions.IncludeValuesInExceptions = false;
        }
    }

    [Theory]
    [InlineData(typeof(Cnh), "026503064-62", "'026******-62' is not a valid CNH.")]
    [InlineData(typeof(TituloEleitor), "1234 5678 20 98", "'123* **** ** 98' is not a valid Título de Eleitor.")]
    [InlineData(typeof(Pis), "120.70458.82-5", "'120.*****.*2-5' is not a valid PIS/PASEP/NIT.")]
    [InlineData(typeof(Renavam), "00639884963", "'006******63' is not a valid RENAVAM.")]
    [InlineData(typeof(TelefoneBr), "(11) 81234-5678", "'(11) 8****-**78' is not a valid Brazilian phone number.")]
    [InlineData(typeof(TelefoneBr), "1234", "'****' is not a valid Brazilian phone number.")]
    [InlineData(typeof(Cns), "898 7654 3210 9871", "'898 **** **** **71' is not a valid CNS (Cartão Nacional de Saúde).")]
    public void Personal_Identifiers_Are_Masked(Type type, string value, string expected)
    {
        FormatException ex = Assert.Throws<FormatException>(() => ParseAs(type, value));
        Assert.Equal(expected, ex.Message);
    }

    [Theory]
    [InlineData(typeof(Cnpj), "11.222.333/0001-82")]
    [InlineData(typeof(Cep), "1234-567")]
    [InlineData(typeof(Placa), "ABCD123")]
    public void Non_Personal_Identifiers_Are_Shown(Type type, string value)
    {
        FormatException ex = Assert.Throws<FormatException>(() => ParseAs(type, value));
        Assert.Contains(value, ex.Message, StringComparison.Ordinal);
    }

    // 2026-12 review follow-up: P3-12 extended to Pix keys. An invalid key is often a mistyped
    // CPF, phone or e-mail, so PixKey.Normalize and the CreateStatic builders mask it with the
    // same rule (3 leading and 2 trailing letters/digits, punctuation kept, fully masked below
    // 11). The masks below are written by hand from that rule.
    [Theory]
    [InlineData("529.982.247-26", "'529.***.***-26'")]
    [InlineData("fulano@@example.com", "'ful***@@*******.*om'")]
    [InlineData("+55 11 1234", "'+** ** ****'")]
    public void Invalid_Pix_Keys_Are_Masked(string key, string preview)
    {
        string expected = preview + " is not a valid Pix key (expected a CPF, CNPJ, e-mail, +55 phone or UUID).";

        FormatException normalize = Assert.Throws<FormatException>(() => PixKey.Normalize(key));
        ArgumentException create = Assert.Throws<ArgumentException>(() => PixPayload.CreateStatic(key, "Fulano de Tal", "BRASILIA"));

        Assert.Equal(expected, normalize.Message);
        Assert.StartsWith(expected, create.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(key, create.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Invalid_Pix_Key_Is_Shown_When_Opted_In()
    {
        try
        {
            BrDocsOptions.IncludeValuesInExceptions = true;
            FormatException ex = Assert.Throws<FormatException>(() => PixKey.Normalize("fulano@@example.com"));
            Assert.StartsWith("'fulano@@example.com' is not a valid Pix key", ex.Message, StringComparison.Ordinal);
        }
        finally
        {
            BrDocsOptions.IncludeValuesInExceptions = false;
        }
    }

    private static object ParseAs(Type type, string value) => type.Name switch
    {
        nameof(Cnh) => Cnh.Parse(value),
        nameof(TituloEleitor) => TituloEleitor.Parse(value),
        nameof(Pis) => Pis.Parse(value),
        nameof(Renavam) => Renavam.Parse(value),
        nameof(TelefoneBr) => TelefoneBr.Parse(value),
        nameof(Cns) => Cns.Parse(value),
        nameof(Cnpj) => Cnpj.Parse(value),
        nameof(Cep) => Cep.Parse(value),
        nameof(Placa) => Placa.Parse(value),
        _ => throw new ArgumentOutOfRangeException(nameof(type)),
    };
}
