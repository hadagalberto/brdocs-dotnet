using System.Text.Json;
using System.Text.Json.Serialization;
using BrDocs.Json;
using Xunit;

namespace BrDocs.Json.Tests;

// Vectors: SINTEGRA worked examples (cad_SP.html 110.042.490.114 and P-01100424.3/002,
// cad_MG.html 062.307.904/0081), the same ones used by the core InscricaoEstadualTests.
public sealed partial class InscricaoEstadualConverterTests
{
    private static readonly JsonSerializerOptions s_formatted = new JsonSerializerOptions().AddBrDocsConverters();
    private static readonly JsonSerializerOptions s_digits = new JsonSerializerOptions().AddBrDocsConverters(BrDocsJsonOptions.DigitsOnly);

    public sealed class Empresa
    {
        public string? Nome { get; set; }

        public InscricaoEstadual? Ie { get; set; }
    }

    [Theory]
    [InlineData(Uf.SP, "110042490114", """{"uf":"SP","numero":"110.042.490.114"}""", """{"uf":"SP","numero":"110042490114"}""")]
    [InlineData(Uf.SP, "P011004243002", """{"uf":"SP","numero":"P-01100424.3/002"}""", """{"uf":"SP","numero":"P011004243002"}""")]
    [InlineData(Uf.MG, "0623079040081", """{"uf":"MG","numero":"062.307.904/0081"}""", """{"uf":"MG","numero":"0623079040081"}""")]
    [InlineData(Uf.RJ, "ISENTO", """{"uf":"RJ","numero":"ISENTO"}""", """{"uf":"RJ","numero":"ISENTO"}""")]
    public void RoundTrips_As_An_Object_With_Uf_And_Numero(Uf uf, string value, string formattedJson, string digitsJson)
    {
        InscricaoEstadual ie = InscricaoEstadual.Parse(value, uf);

        Assert.Equal(formattedJson, JsonSerializer.Serialize(ie, s_formatted));
        Assert.Equal(digitsJson, JsonSerializer.Serialize(ie, s_digits));
        Assert.Equal(ie, JsonSerializer.Deserialize<InscricaoEstadual>(formattedJson, s_formatted));
        Assert.Equal(ie, JsonSerializer.Deserialize<InscricaoEstadual>(digitsJson, s_digits));
        Assert.Equal(ie, JsonSerializer.Deserialize<InscricaoEstadual?>(formattedJson, s_formatted));
    }

    [Theory]
    [InlineData("""{"uf":"sp","numero":"110042490114"}""")]
    [InlineData("""{"UF":"SP","Numero":"110.042.490.114"}""")]
    [InlineData("""{"numero":"110042490114","uf":"SP"}""")]
    [InlineData("""{"uf":35,"numero":"110042490114"}""")]                       // IBGE code
    [InlineData("""{"uf":"SP","extra":{"a":[1,2]},"numero":"110042490114"}""")]   // unknown property ignored
    public void Read_Is_Lenient_About_Case_Order_And_Extra_Properties(string json)
    {
        Assert.Equal(InscricaoEstadual.Parse("110042490114", Uf.SP), JsonSerializer.Deserialize<InscricaoEstadual>(json, s_formatted));
    }

    [Theory]
    [InlineData("""{"uf":"SP","numero":"110042490115"}""")]   // wrong DV
    [InlineData("""{"uf":"MG","numero":"110042490114"}""")]   // valid in SP only
    [InlineData("""{"uf":"XX","numero":"110042490114"}""")]
    [InlineData("""{"uf":99,"numero":"110042490114"}""")]
    [InlineData("""{"uf":true,"numero":"110042490114"}""")]
    [InlineData("""{"uf":"SP","numero":110042490114}""")]     // numero must be a string
    [InlineData("""{"numero":"110042490114"}""")]             // no uf
    [InlineData("""{"uf":"SP"}""")]                           // no numero
    [InlineData("""{}""")]
    [InlineData("\"110.042.490.114\"")]                           // a bare string has no UF
    [InlineData("[]")]
    [InlineData("null")]
    public void Read_Rejects_Invalid_Input(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<InscricaoEstadual>(json, s_formatted));
    }

    [Fact]
    public void A_large_malformed_IE_does_not_produce_an_unbounded_error()
    {
        // The document has a fixed-width presentation and cannot use this many digits.
        // A diagnostic should have constant-size content, even for a large JSON input.
        string invalid = new('2', 64 * 1024);
        string json = $$"""{"uf":"SP","numero":"{{invalid}}"}""";
        JsonException error = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<InscricaoEstadual>(json, s_formatted));
        Assert.Contains("Inscrição Estadual for SP", error.Message, StringComparison.Ordinal);
        Assert.InRange(error.Message.Length, 1, 256);
    }

    [Fact]
    public void Nullable_Property_Handles_Null_And_Values()
    {
        var empresa = new Empresa { Nome = "Exemplo", Ie = InscricaoEstadual.Parse("110042490114", Uf.SP) };
        string json = JsonSerializer.Serialize(empresa, s_formatted);
        Assert.Equal("""{"Nome":"Exemplo","Ie":{"uf":"SP","numero":"110.042.490.114"}}""", json);
        Assert.Equal(empresa.Ie, JsonSerializer.Deserialize<Empresa>(json, s_formatted)!.Ie);

        string withoutIe = JsonSerializer.Serialize(new Empresa { Nome = "Exemplo" }, s_formatted);
        Assert.Equal("""{"Nome":"Exemplo","Ie":null}""", withoutIe);
        Assert.Null(JsonSerializer.Deserialize<Empresa>(withoutIe, s_formatted)!.Ie);
    }

    [Fact]
    public void Default_Value_Cannot_Be_Written()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Serialize(default(InscricaoEstadual), s_formatted));
    }

    [Fact]
    public void Converter_Exposes_Its_Output_Style()
    {
        Assert.True(new InscricaoEstadualJsonConverter().WriteFormatted);
        Assert.False(new InscricaoEstadualJsonConverter(writeFormatted: false).WriteFormatted);
    }

    [Fact]
    public void Source_Generated_Context_RoundTrips()
    {
        InscricaoEstadual ie = InscricaoEstadual.Parse("P-01100424.3/002", Uf.SP);
        string json = JsonSerializer.Serialize(ie, IeJsonContext.Default.InscricaoEstadual);
        Assert.Equal("""{"uf":"SP","numero":"P-01100424.3/002"}""", json);
        Assert.Equal(ie, JsonSerializer.Deserialize(json, IeJsonContext.Default.InscricaoEstadual));
        Assert.Null(JsonSerializer.Deserialize("null", IeJsonContext.Default.NullableInscricaoEstadual));
    }

    [JsonSourceGenerationOptions(Converters = new[] { typeof(InscricaoEstadualJsonConverter) })]
    [JsonSerializable(typeof(InscricaoEstadual))]
    [JsonSerializable(typeof(InscricaoEstadual?))]
    internal sealed partial class IeJsonContext : JsonSerializerContext
    {
    }
}
