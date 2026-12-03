using System.Globalization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BrDocs.EntityFrameworkCore;

/// <summary>
/// Stores a <see cref="Cpf"/> as the 11 digits: <c>ToString("N")</c> on write and
/// <see cref="Cpf.Parse(string)"/> on read. The column defaults to 11 non-Unicode characters.
/// </summary>
/// <remarks>
/// Reading a value that is not a valid <see cref="Cpf"/> throws <see cref="FormatException"/>. The
/// <see langword="default"/> value of the struct is invalid, so map optional documents as
/// <c>Cpf?</c>: EF Core stores <see langword="null"/> without calling the converter.
/// </remarks>
public sealed class CpfValueConverter : ValueConverter<Cpf, string>
{
    /// <summary>The maximum length of the stored text (11).</summary>
    public const int MaxLength = 11;

    private static readonly ConverterMappingHints s_defaultHints = new(size: MaxLength, unicode: false);

    /// <summary>Creates the converter.</summary>
    public CpfValueConverter()
        : this(null)
    {
    }

    /// <summary>Creates the converter with additional mapping hints.</summary>
    /// <param name="mappingHints">
    /// Hints that override the defaults (size 11, non-Unicode); <see langword="null"/> keeps them.
    /// </param>
    public CpfValueConverter(ConverterMappingHints? mappingHints)
        : base(
            value => value.ToString("N", CultureInfo.InvariantCulture),
            text => Cpf.Parse(text),
            s_defaultHints.With(mappingHints))
    {
    }
}

/// <summary>
/// Stores a <see cref="Cnpj"/> as the 14 characters (digits, or uppercase letters and digits for the alphanumeric format): <c>ToString("N")</c> on write and
/// <see cref="Cnpj.Parse(string)"/> on read. The column defaults to 14 non-Unicode characters.
/// </summary>
/// <remarks>
/// Reading a value that is not a valid <see cref="Cnpj"/> throws <see cref="FormatException"/>. The
/// <see langword="default"/> value of the struct is invalid, so map optional documents as
/// <c>Cnpj?</c>: EF Core stores <see langword="null"/> without calling the converter.
/// </remarks>
public sealed class CnpjValueConverter : ValueConverter<Cnpj, string>
{
    /// <summary>The maximum length of the stored text (14).</summary>
    public const int MaxLength = 14;

    private static readonly ConverterMappingHints s_defaultHints = new(size: MaxLength, unicode: false);

    /// <summary>Creates the converter.</summary>
    public CnpjValueConverter()
        : this(null)
    {
    }

    /// <summary>Creates the converter with additional mapping hints.</summary>
    /// <param name="mappingHints">
    /// Hints that override the defaults (size 14, non-Unicode); <see langword="null"/> keeps them.
    /// </param>
    public CnpjValueConverter(ConverterMappingHints? mappingHints)
        : base(
            value => value.ToString("N", CultureInfo.InvariantCulture),
            text => Cnpj.Parse(text),
            s_defaultHints.With(mappingHints))
    {
    }
}

/// <summary>
/// Stores a <see cref="Cep"/> as the 8 digits: <c>ToString("N")</c> on write and
/// <see cref="Cep.Parse(string)"/> on read. The column defaults to 8 non-Unicode characters.
/// </summary>
/// <remarks>
/// Reading a value that is not a valid <see cref="Cep"/> throws <see cref="FormatException"/>. The
/// <see langword="default"/> value of the struct is invalid, so map optional documents as
/// <c>Cep?</c>: EF Core stores <see langword="null"/> without calling the converter.
/// </remarks>
public sealed class CepValueConverter : ValueConverter<Cep, string>
{
    /// <summary>The maximum length of the stored text (8).</summary>
    public const int MaxLength = 8;

    private static readonly ConverterMappingHints s_defaultHints = new(size: MaxLength, unicode: false);

    /// <summary>Creates the converter.</summary>
    public CepValueConverter()
        : this(null)
    {
    }

    /// <summary>Creates the converter with additional mapping hints.</summary>
    /// <param name="mappingHints">
    /// Hints that override the defaults (size 8, non-Unicode); <see langword="null"/> keeps them.
    /// </param>
    public CepValueConverter(ConverterMappingHints? mappingHints)
        : base(
            value => value.ToString("N", CultureInfo.InvariantCulture),
            text => Cep.Parse(text),
            s_defaultHints.With(mappingHints))
    {
    }
}

/// <summary>
/// Stores a <see cref="Pis"/> as the 11 digits: <c>ToString("N")</c> on write and
/// <see cref="Pis.Parse(string)"/> on read. The column defaults to 11 non-Unicode characters.
/// </summary>
/// <remarks>
/// Reading a value that is not a valid <see cref="Pis"/> throws <see cref="FormatException"/>. The
/// <see langword="default"/> value of the struct is invalid, so map optional documents as
/// <c>Pis?</c>: EF Core stores <see langword="null"/> without calling the converter.
/// </remarks>
public sealed class PisValueConverter : ValueConverter<Pis, string>
{
    /// <summary>The maximum length of the stored text (11).</summary>
    public const int MaxLength = 11;

    private static readonly ConverterMappingHints s_defaultHints = new(size: MaxLength, unicode: false);

    /// <summary>Creates the converter.</summary>
    public PisValueConverter()
        : this(null)
    {
    }

    /// <summary>Creates the converter with additional mapping hints.</summary>
    /// <param name="mappingHints">
    /// Hints that override the defaults (size 11, non-Unicode); <see langword="null"/> keeps them.
    /// </param>
    public PisValueConverter(ConverterMappingHints? mappingHints)
        : base(
            value => value.ToString("N", CultureInfo.InvariantCulture),
            text => Pis.Parse(text),
            s_defaultHints.With(mappingHints))
    {
    }
}

/// <summary>
/// Stores a <see cref="TituloEleitor"/> as the 12 digits: <c>ToString("N")</c> on write and
/// <see cref="TituloEleitor.Parse(string)"/> on read. The column defaults to 12 non-Unicode characters.
/// </summary>
/// <remarks>
/// Reading a value that is not a valid <see cref="TituloEleitor"/> throws <see cref="FormatException"/>. The
/// <see langword="default"/> value of the struct is invalid, so map optional documents as
/// <c>TituloEleitor?</c>: EF Core stores <see langword="null"/> without calling the converter.
/// </remarks>
public sealed class TituloEleitorValueConverter : ValueConverter<TituloEleitor, string>
{
    /// <summary>The maximum length of the stored text (12).</summary>
    public const int MaxLength = 12;

    private static readonly ConverterMappingHints s_defaultHints = new(size: MaxLength, unicode: false);

    /// <summary>Creates the converter.</summary>
    public TituloEleitorValueConverter()
        : this(null)
    {
    }

    /// <summary>Creates the converter with additional mapping hints.</summary>
    /// <param name="mappingHints">
    /// Hints that override the defaults (size 12, non-Unicode); <see langword="null"/> keeps them.
    /// </param>
    public TituloEleitorValueConverter(ConverterMappingHints? mappingHints)
        : base(
            value => value.ToString("N", CultureInfo.InvariantCulture),
            text => TituloEleitor.Parse(text),
            s_defaultHints.With(mappingHints))
    {
    }
}

/// <summary>
/// Stores a <see cref="Cnh"/> as the 11 digits: <c>ToString("N")</c> on write and
/// <see cref="Cnh.Parse(string)"/> on read. The column defaults to 11 non-Unicode characters.
/// </summary>
/// <remarks>
/// Reading a value that is not a valid <see cref="Cnh"/> throws <see cref="FormatException"/>. The
/// <see langword="default"/> value of the struct is invalid, so map optional documents as
/// <c>Cnh?</c>: EF Core stores <see langword="null"/> without calling the converter.
/// </remarks>
public sealed class CnhValueConverter : ValueConverter<Cnh, string>
{
    /// <summary>The maximum length of the stored text (11).</summary>
    public const int MaxLength = 11;

    private static readonly ConverterMappingHints s_defaultHints = new(size: MaxLength, unicode: false);

    /// <summary>Creates the converter.</summary>
    public CnhValueConverter()
        : this(null)
    {
    }

    /// <summary>Creates the converter with additional mapping hints.</summary>
    /// <param name="mappingHints">
    /// Hints that override the defaults (size 11, non-Unicode); <see langword="null"/> keeps them.
    /// </param>
    public CnhValueConverter(ConverterMappingHints? mappingHints)
        : base(
            value => value.ToString("N", CultureInfo.InvariantCulture),
            text => Cnh.Parse(text),
            s_defaultHints.With(mappingHints))
    {
    }
}

/// <summary>
/// Stores a <see cref="Renavam"/> as the 11 digits (legacy 9-digit numbers are zero-padded): <c>ToString("N")</c> on write and
/// <see cref="Renavam.Parse(string)"/> on read. The column defaults to 11 non-Unicode characters.
/// </summary>
/// <remarks>
/// Reading a value that is not a valid <see cref="Renavam"/> throws <see cref="FormatException"/>. The
/// <see langword="default"/> value of the struct is invalid, so map optional documents as
/// <c>Renavam?</c>: EF Core stores <see langword="null"/> without calling the converter.
/// </remarks>
public sealed class RenavamValueConverter : ValueConverter<Renavam, string>
{
    /// <summary>The maximum length of the stored text (11).</summary>
    public const int MaxLength = 11;

    private static readonly ConverterMappingHints s_defaultHints = new(size: MaxLength, unicode: false);

    /// <summary>Creates the converter.</summary>
    public RenavamValueConverter()
        : this(null)
    {
    }

    /// <summary>Creates the converter with additional mapping hints.</summary>
    /// <param name="mappingHints">
    /// Hints that override the defaults (size 11, non-Unicode); <see langword="null"/> keeps them.
    /// </param>
    public RenavamValueConverter(ConverterMappingHints? mappingHints)
        : base(
            value => value.ToString("N", CultureInfo.InvariantCulture),
            text => Renavam.Parse(text),
            s_defaultHints.With(mappingHints))
    {
    }
}

/// <summary>
/// Stores a <see cref="Placa"/> as the 7 characters without the legacy dash: <c>ToString("N")</c> on write and
/// <see cref="Placa.Parse(string)"/> on read. The column defaults to 7 non-Unicode characters.
/// </summary>
/// <remarks>
/// Reading a value that is not a valid <see cref="Placa"/> throws <see cref="FormatException"/>. Map
/// optional plates as <c>Placa?</c>: EF Core stores <see langword="null"/> without calling the
/// converter.
/// </remarks>
public sealed class PlacaValueConverter : ValueConverter<Placa, string>
{
    /// <summary>The maximum length of the stored text (7).</summary>
    public const int MaxLength = 7;

    private static readonly ConverterMappingHints s_defaultHints = new(size: MaxLength, unicode: false);

    /// <summary>Creates the converter.</summary>
    public PlacaValueConverter()
        : this(null)
    {
    }

    /// <summary>Creates the converter with additional mapping hints.</summary>
    /// <param name="mappingHints">
    /// Hints that override the defaults (size 7, non-Unicode); <see langword="null"/> keeps them.
    /// </param>
    public PlacaValueConverter(ConverterMappingHints? mappingHints)
        : base(
            value => value.ToString("N", CultureInfo.InvariantCulture),
            text => Placa.Parse(text),
            s_defaultHints.With(mappingHints))
    {
    }
}

/// <summary>
/// Stores a <see cref="TelefoneBr"/> as the national digits: DDD + subscriber, 10 digits for fixed lines and 11 for mobiles, without the +55 prefix: <c>ToString("N")</c> on write and
/// <see cref="TelefoneBr.Parse(string)"/> on read. The column defaults to 11 non-Unicode characters.
/// </summary>
/// <remarks>
/// Reading a value that is not a valid <see cref="TelefoneBr"/> throws <see cref="FormatException"/>. The
/// <see langword="default"/> value of the struct is invalid, so map optional documents as
/// <c>TelefoneBr?</c>: EF Core stores <see langword="null"/> without calling the converter.
/// </remarks>
public sealed class TelefoneBrValueConverter : ValueConverter<TelefoneBr, string>
{
    /// <summary>The maximum length of the stored text (11).</summary>
    public const int MaxLength = 11;

    private static readonly ConverterMappingHints s_defaultHints = new(size: MaxLength, unicode: false);

    /// <summary>Creates the converter.</summary>
    public TelefoneBrValueConverter()
        : this(null)
    {
    }

    /// <summary>Creates the converter with additional mapping hints.</summary>
    /// <param name="mappingHints">
    /// Hints that override the defaults (size 11, non-Unicode); <see langword="null"/> keeps them.
    /// </param>
    public TelefoneBrValueConverter(ConverterMappingHints? mappingHints)
        : base(
            value => value.ToString("N", CultureInfo.InvariantCulture),
            text => TelefoneBr.Parse(text),
            s_defaultHints.With(mappingHints))
    {
    }
}

/// <summary>
/// Stores a <see cref="Boleto"/> as the 44-digit código de barras: <c>ToString("B")</c> on write and
/// <see cref="Boleto.Parse(string)"/> on read. The column defaults to 44 non-Unicode characters.
/// </summary>
/// <remarks>
/// Reading a value that is not a valid <see cref="Boleto"/> throws <see cref="FormatException"/>. The
/// <see langword="default"/> value of the struct is invalid, so map optional documents as
/// <c>Boleto?</c>: EF Core stores <see langword="null"/> without calling the converter.
/// </remarks>
public sealed class BoletoValueConverter : ValueConverter<Boleto, string>
{
    /// <summary>The maximum length of the stored text (44).</summary>
    public const int MaxLength = 44;

    private static readonly ConverterMappingHints s_defaultHints = new(size: MaxLength, unicode: false);

    /// <summary>Creates the converter.</summary>
    public BoletoValueConverter()
        : this(null)
    {
    }

    /// <summary>Creates the converter with additional mapping hints.</summary>
    /// <param name="mappingHints">
    /// Hints that override the defaults (size 44, non-Unicode); <see langword="null"/> keeps them.
    /// </param>
    public BoletoValueConverter(ConverterMappingHints? mappingHints)
        : base(
            value => value.ToString("B", CultureInfo.InvariantCulture),
            text => Boleto.Parse(text),
            s_defaultHints.With(mappingHints))
    {
    }
}

/// <summary>
/// Stores a <see cref="Arrecadacao"/> as the 44-digit código de barras: <c>ToString("B")</c> on write and
/// <see cref="Arrecadacao.Parse(string)"/> on read. The column defaults to 44 non-Unicode characters.
/// </summary>
/// <remarks>
/// Reading a value that is not a valid <see cref="Arrecadacao"/> throws <see cref="FormatException"/>. The
/// <see langword="default"/> value of the struct is invalid, so map optional documents as
/// <c>Arrecadacao?</c>: EF Core stores <see langword="null"/> without calling the converter.
/// </remarks>
public sealed class ArrecadacaoValueConverter : ValueConverter<Arrecadacao, string>
{
    /// <summary>The maximum length of the stored text (44).</summary>
    public const int MaxLength = 44;

    private static readonly ConverterMappingHints s_defaultHints = new(size: MaxLength, unicode: false);

    /// <summary>Creates the converter.</summary>
    public ArrecadacaoValueConverter()
        : this(null)
    {
    }

    /// <summary>Creates the converter with additional mapping hints.</summary>
    /// <param name="mappingHints">
    /// Hints that override the defaults (size 44, non-Unicode); <see langword="null"/> keeps them.
    /// </param>
    public ArrecadacaoValueConverter(ConverterMappingHints? mappingHints)
        : base(
            value => value.ToString("B", CultureInfo.InvariantCulture),
            text => Arrecadacao.Parse(text),
            s_defaultHints.With(mappingHints))
    {
    }
}

/// <summary>
/// Stores a <see cref="ChaveAcesso"/> as the 44 characters: <c>ToString("N")</c> on write and
/// <see cref="ChaveAcesso.Parse(string)"/> on read. The column defaults to 44 non-Unicode characters.
/// </summary>
/// <remarks>
/// Reading a value that is not a valid <see cref="ChaveAcesso"/> throws <see cref="FormatException"/>. The
/// <see langword="default"/> value of the struct is invalid, so map optional documents as
/// <c>ChaveAcesso?</c>: EF Core stores <see langword="null"/> without calling the converter.
/// </remarks>
public sealed class ChaveAcessoValueConverter : ValueConverter<ChaveAcesso, string>
{
    /// <summary>The maximum length of the stored text (44).</summary>
    public const int MaxLength = 44;

    private static readonly ConverterMappingHints s_defaultHints = new(size: MaxLength, unicode: false);

    /// <summary>Creates the converter.</summary>
    public ChaveAcessoValueConverter()
        : this(null)
    {
    }

    /// <summary>Creates the converter with additional mapping hints.</summary>
    /// <param name="mappingHints">
    /// Hints that override the defaults (size 44, non-Unicode); <see langword="null"/> keeps them.
    /// </param>
    public ChaveAcessoValueConverter(ConverterMappingHints? mappingHints)
        : base(
            value => value.ToString("N", CultureInfo.InvariantCulture),
            text => ChaveAcesso.Parse(text),
            s_defaultHints.With(mappingHints))
    {
    }
}

/// <summary>
/// Stores a <see cref="Cns"/> as the 15 digits: <c>ToString("N")</c> on write and
/// <see cref="Cns.Parse(string)"/> on read. The column defaults to 15 non-Unicode characters.
/// </summary>
/// <remarks>
/// Reading a value that is not a valid <see cref="Cns"/> throws <see cref="FormatException"/>. The
/// <see langword="default"/> value of the struct is invalid, so map optional documents as
/// <c>Cns?</c>: EF Core stores <see langword="null"/> without calling the converter.
/// </remarks>
public sealed class CnsValueConverter : ValueConverter<Cns, string>
{
    /// <summary>The maximum length of the stored text (15).</summary>
    public const int MaxLength = 15;

    private static readonly ConverterMappingHints s_defaultHints = new(size: MaxLength, unicode: false);

    /// <summary>Creates the converter.</summary>
    public CnsValueConverter()
        : this(null)
    {
    }

    /// <summary>Creates the converter with additional mapping hints.</summary>
    /// <param name="mappingHints">
    /// Hints that override the defaults (size 15, non-Unicode); <see langword="null"/> keeps them.
    /// </param>
    public CnsValueConverter(ConverterMappingHints? mappingHints)
        : base(
            value => value.ToString("N", CultureInfo.InvariantCulture),
            text => Cns.Parse(text),
            s_defaultHints.With(mappingHints))
    {
    }
}
