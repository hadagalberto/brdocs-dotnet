using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace BrDocs.OpenApi;

/// <summary>Replaces the reflected object schema of a BrDocs value object with a string schema.</summary>
internal sealed class BrDocsSchemaTransformer : IOpenApiSchemaTransformer
{
    public static readonly BrDocsSchemaTransformer Instance = new();

    // Pattern: the formatted form (= example) or the digits-only form ("N"). Letters are accepted in
    // either case where the parser accepts them (alphanumeric CNPJ and DF-e keys, plates).
    private static readonly Dictionary<Type, (string Pattern, string Example)> s_schemas = new()
    {
        [typeof(Cpf)] = (@"^(\d{3}\.\d{3}\.\d{3}-\d{2}|\d{11})$", "529.982.247-25"),
        [typeof(Cnpj)] = (@"^([0-9A-Za-z]{2}\.[0-9A-Za-z]{3}\.[0-9A-Za-z]{3}/[0-9A-Za-z]{4}-\d{2}|[0-9A-Za-z]{12}\d{2})$", "12.ABC.345/01DE-35"),
        [typeof(Cep)] = (@"^(\d{5}-\d{3}|\d{8})$", "01310-100"),
        [typeof(Pis)] = (@"^(\d{3}\.\d{5}\.\d{2}-\d|\d{11})$", "120.70458.82-4"),
        [typeof(TituloEleitor)] = (@"^(\d{4} \d{4} \d{2} \d{2}|\d{12})$", "1234 5678 20 97"),
        [typeof(Cnh)] = (@"^(\d{9}-\d{2}|\d{11})$", "026503064-61"),
        // RENAVAM has no punctuation; legacy 9-digit numbers are accepted and zero-padded.
        [typeof(Renavam)] = (@"^(\d{11}|\d{9})$", "00639884962"),
        // Legacy plates are written "ABC-1234"; Mercosul plates have no dash.
        [typeof(Placa)] = (@"^([A-Za-z]{3}-?\d{4}|[A-Za-z]{3}\d[A-Za-z]\d{2}|000-?0000)$", "ABC1D23"),
        // Geographic display form, non-geographic display forms ("0800 123 4567", "4004-0001"),
        // E.164 (+55...) or digits only (8 to 11 digits: nationwide, fixed, mobile and 0800 numbers).
        [typeof(TelefoneBr)] = (@"^(\(\d{2}\) \d{4,5}-\d{4}|0[3589]00 \d{3} \d{4}|\d{4}-\d{4}|\+55\d{8,11}|\d{8,11})$", "(11) 91234-5678"),
        // Formatted linha digitável, its 47 digits, or the 44-digit código de barras.
        [typeof(Boleto)] = (@"^(\d{5}\.\d{5} \d{5}\.\d{6} \d{5}\.\d{6} \d \d{14}|\d{47}|\d{44})$", "10492.00650 61000.100042 00997.263900 9 89810000021403"),
        // Formatted linha digitável, its 48 digits, or the 44-digit código de barras.
        [typeof(Arrecadacao)] = (@"^(\d{11}-\d \d{11}-\d \d{11}-\d \d{11}-\d|\d{48}|\d{44})$", "83860000005-0 09600019000-9 00080178230-9 00034306271-2"),
        [typeof(ChaveAcesso)] = (@"^([0-9A-Za-z]{4}( [0-9A-Za-z]{4}){10}|[0-9A-Za-z]{44})$", "5206 0433 0099 1100 2506 5501 2000 0007 8002 6730 1615"),
        [typeof(Cns)] = (@"^(\d{3} \d{4} \d{4} \d{4}|\d{15})$", "898 7654 3210 9870"),
    };

    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        Type type = context.JsonTypeInfo.Type;
        Type? underlying = Nullable.GetUnderlyingType(type);
        if (s_schemas.TryGetValue(underlying ?? type, out (string Pattern, string Example) entry))
        {
            Apply(schema, entry.Pattern, entry.Example, nullable: underlying is not null);
        }
        return Task.CompletedTask;
    }

    private static void Apply(OpenApiSchema schema, string pattern, string example, bool nullable)
    {
        schema.Type = nullable ? JsonSchemaType.String | JsonSchemaType.Null : JsonSchemaType.String;
        schema.Pattern = pattern;
        // "example" is valid in both OpenAPI 3.0 and 3.1 documents (OpenApiOptions.OpenApiVersion);
        // the JSON Schema "examples" array that Microsoft.OpenApi recommends exists only in 3.1.
#pragma warning disable CS0618 // OpenApiSchema.Example is obsolete in favour of Examples.
        schema.Example = JsonValue.Create(example);
#pragma warning restore CS0618

        // Drop everything the generator derived from the struct's public properties.
        schema.Format = null;
        schema.Properties = null;
        schema.Required = null;
        schema.AdditionalProperties = null;
        schema.AllOf = null;
        schema.AnyOf = null;
        schema.OneOf = null;
        schema.Items = null;
        schema.Enum = null;
        schema.Discriminator = null;
    }
}
