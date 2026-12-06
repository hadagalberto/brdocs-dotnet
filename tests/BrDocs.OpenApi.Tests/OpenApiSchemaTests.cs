using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using BrDocs.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BrDocs.OpenApi.Tests;

/// <summary>
/// Hosts a minimal API whose request/response type has a property of every BrDocs value object
/// (plain and nullable), fetches <c>/openapi/v1.json</c> from the .NET 10 generator and checks the
/// schema each property resolves to, following <c>$ref</c>s rather than assuming component names.
/// </summary>
public sealed class OpenApiSchemaTests
{
    // Property name (camelCase) -> the forms a client may send or receive for that type.
    public static TheoryData<string> Properties => new()
    {
        "cpf", "cnpj", "cep", "pis", "tituloEleitor", "cnh", "renavam", "placa", "telefone", "boleto",
        "arrecadacao", "chaveAcesso", "cns",
    };

    [Theory]
    [MemberData(nameof(Properties))]
    public async Task Every_Value_Object_Is_A_String_With_Pattern_And_Example(string property)
    {
        JsonObject document = await GetDocumentAsync(addBrDocsSchemas: true, addJsonConverters: true);

        JsonObject schema = Resolve(document, PropertySchema(document, property));
        AssertStringSchema(schema);

        // Nullable<T> is documented by the generator as oneOf [null, <the same schema>].
        JsonObject optional = PropertySchema(document, "optional" + char.ToUpperInvariant(property[0]) + property[1..]);
        JsonArray oneOf = optional["oneOf"]!.AsArray();
        Assert.Contains(oneOf, item => item!["type"]?.GetValue<string>() == "null");
        JsonObject nonNull = Resolve(document, oneOf.Single(item => item!["type"]?.GetValue<string>() != "null")!.AsObject());
        Assert.True(JsonNode.DeepEquals(schema, nonNull));
    }

    [Theory]
    [MemberData(nameof(Properties))]
    public async Task Patterns_Accept_The_Formatted_And_Digits_Only_Forms(string property)
    {
        JsonObject document = await GetDocumentAsync(addBrDocsSchemas: true, addJsonConverters: false);
        JsonObject schema = Resolve(document, PropertySchema(document, property));
        Regex pattern = new(schema["pattern"]!.GetValue<string>(), RegexOptions.CultureInvariant);
        string example = schema["example"]!.GetValue<string>();

        string[] forms = property switch
        {
            "cpf" => Forms<Cpf>(example),
            "cnpj" => Forms<Cnpj>(example),
            "cep" => Forms<Cep>(example),
            "pis" => Forms<Pis>(example),
            "tituloEleitor" => Forms<TituloEleitor>(example),
            "cnh" => Forms<Cnh>(example),
            "renavam" => Forms<Renavam>(example),
            "placa" => [.. Forms<Placa>(example), .. Forms<Placa>("ABC-1234")],
            "telefone" => [.. Forms<TelefoneBr>(example), .. Forms<TelefoneBr>("(11) 3123-4567"), TelefoneBr.Parse(example).ToE164(),
                .. Forms<TelefoneBr>("0800 123 4567"), TelefoneBr.Parse("0800 123 4567").ToE164(), .. Forms<TelefoneBr>("4004-0001"), TelefoneBr.Parse("4004-0001").ToE164()],
            "boleto" => [.. Forms<Boleto>(example), Boleto.Parse(example).ToString("B", CultureInfo.InvariantCulture)],
            "arrecadacao" => [.. Forms<Arrecadacao>(example), Arrecadacao.Parse(example).ToString("B", CultureInfo.InvariantCulture)],
            "chaveAcesso" => [.. Forms<ChaveAcesso>(example), .. Forms<ChaveAcesso>("3126 0812 ABC3 4501 DE35 5800 2000 0048 2117 3019 2840")],
            "cns" => Forms<Cns>(example),
            _ => throw new ArgumentOutOfRangeException(nameof(property)),
        };

        Assert.Equal(example, forms[0]); // the example is the formatted form
        foreach (string form in forms)
        {
            Assert.Matches(pattern, form);
        }
        Assert.DoesNotMatch(pattern, "abc");
        Assert.DoesNotMatch(pattern, example + "0");
    }

    [Fact]
    public async Task Schemas_Do_Not_Depend_On_The_Json_Converters()
    {
        JsonObject withConverters = await GetDocumentAsync(addBrDocsSchemas: true, addJsonConverters: true);
        JsonObject withoutConverters = await GetDocumentAsync(addBrDocsSchemas: true, addJsonConverters: false);

        Assert.True(JsonNode.DeepEquals(withConverters["components"], withoutConverters["components"]));
    }

    [Fact]
    public async Task Without_The_Transformer_The_Generator_Documents_Objects()
    {
        // The baseline this package exists for: reflection over the struct yields an object, and
        // with the BrDocs.Json converters registered an untyped {} schema.
        JsonObject reflected = await GetDocumentAsync(addBrDocsSchemas: false, addJsonConverters: false);
        JsonObject cpf = Resolve(reflected, PropertySchema(reflected, "cpf"));
        Assert.Equal("object", cpf["type"]!.GetValue<string>());
        Assert.NotNull(cpf["properties"]!["fiscalRegion"]);

        JsonObject converted = await GetDocumentAsync(addBrDocsSchemas: false, addJsonConverters: true);
        Assert.Null(Resolve(converted, PropertySchema(converted, "cpf"))["type"]);
    }

    [Fact]
    public void AddBrDocsSchemas_Rejects_Null_And_Returns_The_Options()
    {
        OpenApiOptions options = new();
        Assert.Same(options, options.AddBrDocsSchemas());
        Assert.Throws<ArgumentNullException>(() => BrDocsOpenApiOptionsExtensions.AddBrDocsSchemas(null!));
    }

    [Fact]
    public async Task Plate_schema_accepts_the_documented_zero_default()
    {
        // BrDocs' default plate is explicitly a valid structural sentinel in both READMEs.
        // OAS pattern must accept the same strings written by the JSON converter.
        JsonObject document = await GetDocumentAsync(addBrDocsSchemas: true, addJsonConverters: true);
        JsonObject schema = Resolve(document, PropertySchema(document, "placa"));
        string pattern = schema["pattern"]!.GetValue<string>();
        Assert.Matches(pattern, "000-0000");
        Assert.Matches(pattern, "0000000");
        Assert.DoesNotMatch(pattern, "000-0001");
    }

    private static void AssertStringSchema(JsonObject schema)
    {
        Assert.Equal("string", schema["type"]!.GetValue<string>());
        Assert.False(string.IsNullOrEmpty(schema["pattern"]?.GetValue<string>()));
        Assert.False(string.IsNullOrEmpty(schema["example"]?.GetValue<string>()));
        foreach (string leftover in new[] { "properties", "required", "additionalProperties", "allOf", "anyOf", "oneOf", "format" })
        {
            Assert.False(schema.ContainsKey(leftover), $"unexpected '{leftover}' in {schema.ToJsonString()}");
        }
    }

    private static string[] Forms<T>(string text)
        where T : ISpanParsable<T>, IFormattable
    {
        T value = T.Parse(text, CultureInfo.InvariantCulture);
        return [value.ToString(null, CultureInfo.InvariantCulture), value.ToString("N", CultureInfo.InvariantCulture)];
    }

    // The schema of one property of the POST /documents request body.
    private static JsonObject PropertySchema(JsonObject document, string property)
    {
        JsonObject body = document["paths"]!["/documents"]!["post"]!["requestBody"]!["content"]!["application/json"]!["schema"]!.AsObject();
        JsonObject properties = Resolve(document, body)["properties"]!.AsObject();
        return properties[property]!.AsObject();
    }

    private static JsonObject Resolve(JsonObject document, JsonObject schema)
    {
        while (schema["$ref"]?.GetValue<string>() is { } reference)
        {
            Assert.StartsWith("#/", reference, StringComparison.Ordinal);
            JsonNode node = document;
            foreach (string segment in reference[2..].Split('/'))
            {
                node = node[segment]!;
            }
            schema = node.AsObject();
        }
        return schema;
    }

    private static async Task<JsonObject> GetDocumentAsync(bool addBrDocsSchemas, bool addJsonConverters)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddOpenApi(options =>
        {
            if (addBrDocsSchemas)
            {
                options.AddBrDocsSchemas();
            }
        });
        if (addJsonConverters)
        {
            builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.AddBrDocsConverters());
        }
        await using WebApplication app = builder.Build();
        app.MapOpenApi();
        app.MapPost("/documents", (AllDocuments documents) => documents);
        await app.StartAsync();
        try
        {
            using HttpClient client = app.GetTestClient();
            return JsonNode.Parse(await client.GetStringAsync("/openapi/v1.json"))!.AsObject();
        }
        finally
        {
            await app.StopAsync();
        }
    }
}

public sealed record AllDocuments(
    Cpf Cpf, Cnpj Cnpj, Cep Cep, Pis Pis, TituloEleitor TituloEleitor, Cnh Cnh, Renavam Renavam,
    Placa Placa, TelefoneBr Telefone, Boleto Boleto, Arrecadacao Arrecadacao, ChaveAcesso ChaveAcesso, Cns Cns,
    Cpf? OptionalCpf, Cnpj? OptionalCnpj, Cep? OptionalCep, Pis? OptionalPis, TituloEleitor? OptionalTituloEleitor,
    Cnh? OptionalCnh, Renavam? OptionalRenavam, Placa? OptionalPlaca, TelefoneBr? OptionalTelefone,
    Boleto? OptionalBoleto, Arrecadacao? OptionalArrecadacao, ChaveAcesso? OptionalChaveAcesso, Cns? OptionalCns);
