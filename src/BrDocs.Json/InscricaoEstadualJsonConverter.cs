using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BrDocs.Json;

/// <summary>
/// Serializes an <see cref="InscricaoEstadual"/> as a JSON object carrying its UF, because an IE can
/// only be validated together with the UF that issued it:
/// <c>{"uf":"SP","numero":"110.042.490.114"}</c>.
/// </summary>
/// <remarks>
/// <para>
/// <c>uf</c> is the two-letter abbreviation (case-insensitive on read; a numeric IBGE code such as
/// <c>35</c> is also accepted on read). <c>numero</c> is the IE, formatted or not, or the literal
/// <c>ISENTO</c>. Property names are matched case-insensitively and are not affected by
/// <see cref="JsonSerializerOptions.PropertyNamingPolicy"/>; other properties are ignored.
/// </para>
/// <para>
/// On write, <c>numero</c> uses the presentation format of the UF or digits only, according to
/// <see cref="WriteFormatted"/>. The <see langword="default"/> value (no UF) cannot be written; use
/// <c>InscricaoEstadual?</c> to represent a missing IE.
/// </para>
/// </remarks>
public sealed class InscricaoEstadualJsonConverter : JsonConverter<InscricaoEstadual>
{
    private const string UfPropertyName = "uf";
    private const string NumeroPropertyName = "numero";

    /// <summary>Creates a converter using <see cref="BrDocsJsonOptions.Default"/>.</summary>
    public InscricaoEstadualJsonConverter() : this(BrDocsJsonOptions.Default.WriteFormatted)
    {
    }

    /// <summary>Creates a converter with an explicit output style.</summary>
    /// <param name="writeFormatted">Whether <c>numero</c> is written in the presentation format of the UF.</param>
    public InscricaoEstadualJsonConverter(bool writeFormatted) => WriteFormatted = writeFormatted;

    /// <summary>Whether <c>numero</c> is written in the presentation format instead of digits only.</summary>
    public bool WriteFormatted { get; }

    /// <inheritdoc />
    public override bool HandleNull => true;

    /// <inheritdoc />
    public override InscricaoEstadual Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            throw new JsonException("Null is not a valid Inscrição Estadual value; use a nullable type to represent a missing document.");
        }
        if (reader.TokenType != JsonTokenType.StartObject)
        {
            throw new JsonException($"Expected a JSON object {{\"uf\":...,\"numero\":...}} for an Inscrição Estadual, but found {reader.TokenType}.");
        }
        Uf? uf = null;
        string? numero = null;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                throw new JsonException($"Unexpected {reader.TokenType} in an Inscrição Estadual object.");
            }
            string name = reader.GetString()!;
            reader.Read();
            if (string.Equals(name, UfPropertyName, StringComparison.OrdinalIgnoreCase))
            {
                uf = ReadUf(ref reader);
            }
            else if (string.Equals(name, NumeroPropertyName, StringComparison.OrdinalIgnoreCase))
            {
                if (reader.TokenType != JsonTokenType.String)
                {
                    throw new JsonException($"Expected a JSON string for the Inscrição Estadual \"numero\", but found {reader.TokenType}.");
                }
                numero = reader.GetString();
            }
            else
            {
                reader.Skip();
            }
        }
        if (uf is not { } resolved)
        {
            throw new JsonException("The Inscrição Estadual object has no \"uf\" property.");
        }
        if (numero is null)
        {
            throw new JsonException("The Inscrição Estadual object has no \"numero\" property.");
        }
        if (!InscricaoEstadual.TryParse(numero, resolved, out InscricaoEstadual result))
        {
            throw new JsonException($"'{numero}' is not a valid Inscrição Estadual for {resolved.ToAbbreviation()}.");
        }
        return result;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, InscricaoEstadual value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (!value.Uf.IsDefined())
        {
            throw new JsonException("The default InscricaoEstadual (without a UF) cannot be serialized; use InscricaoEstadual? for a missing IE.");
        }
        writer.WriteStartObject();
        writer.WriteString(UfPropertyName, value.Uf.ToAbbreviation());
        writer.WriteString(NumeroPropertyName, WriteFormatted ? value.ToString() : value.ToString("N", CultureInfo.InvariantCulture));
        writer.WriteEndObject();
    }

    private static Uf ReadUf(ref Utf8JsonReader reader)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.String:
                string? text = reader.GetString();
                if (UfExtensions.TryParseAbbreviation(text, out Uf byAbbreviation))
                {
                    return byAbbreviation;
                }
                throw new JsonException($"'{text}' is not a Brazilian UF abbreviation.");
            case JsonTokenType.Number:
                if (reader.TryGetInt32(out int code) && UfExtensions.TryFromIbgeCode(code, out Uf byCode))
                {
                    return byCode;
                }
                throw new JsonException("The \"uf\" number is not an IBGE UF code.");
            default:
                throw new JsonException($"Expected a UF abbreviation or IBGE code for \"uf\", but found {reader.TokenType}.");
        }
    }
}
