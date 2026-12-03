using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace BrDocs.EntityFrameworkCore;

/// <summary>Registers the BrDocs value converters as EF Core pre-conventions.</summary>
public static class BrDocsModelConfigurationBuilderExtensions
{
    /// <summary>
    /// Maps every property of a BrDocs value object type (and of its <see cref="Nullable{T}"/>
    /// counterpart) to a non-Unicode string column holding the digits-only text, with a maximum
    /// length that fits the document. Call it from <c>DbContext.ConfigureConventions</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Covered types: <see cref="Cpf"/>, <see cref="Cnpj"/>, <see cref="Cep"/>, <see cref="Pis"/>,
    /// <see cref="TituloEleitor"/>, <see cref="Cnh"/>, <see cref="Renavam"/>, <see cref="Placa"/>,
    /// <see cref="TelefoneBr"/>, <see cref="Boleto"/>, <see cref="Arrecadacao"/> (both stored as the
    /// 44-digit código de barras), <see cref="ChaveAcesso"/> and <see cref="Cns"/>.
    /// </para>
    /// <para>
    /// <see cref="InscricaoEstadual"/> is not covered: an IE is only meaningful together with its
    /// <see cref="Uf"/>, which a single text column cannot carry. Store the UF and the
    /// <c>ToString("N")</c> digits in two columns and rebuild it with
    /// <see cref="InscricaoEstadual.Parse(string, Uf)"/>.
    /// </para>
    /// <para>
    /// Explicit <c>HasConversion</c>/<c>HasMaxLength</c> calls in <c>OnModelCreating</c> still
    /// override these defaults per property.
    /// </para>
    /// </remarks>
    /// <param name="builder">The builder passed to <c>ConfigureConventions</c>.</param>
    /// <returns>The same <paramref name="builder"/>, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static ModelConfigurationBuilder AddBrDocsConventions(this ModelConfigurationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        Add<Cpf, CpfValueConverter>(builder, CpfValueConverter.MaxLength);
        Add<Cnpj, CnpjValueConverter>(builder, CnpjValueConverter.MaxLength);
        Add<Cep, CepValueConverter>(builder, CepValueConverter.MaxLength);
        Add<Pis, PisValueConverter>(builder, PisValueConverter.MaxLength);
        Add<TituloEleitor, TituloEleitorValueConverter>(builder, TituloEleitorValueConverter.MaxLength);
        Add<Cnh, CnhValueConverter>(builder, CnhValueConverter.MaxLength);
        Add<Renavam, RenavamValueConverter>(builder, RenavamValueConverter.MaxLength);
        Add<Placa, PlacaValueConverter>(builder, PlacaValueConverter.MaxLength);
        Add<TelefoneBr, TelefoneBrValueConverter>(builder, TelefoneBrValueConverter.MaxLength);
        Add<Boleto, BoletoValueConverter>(builder, BoletoValueConverter.MaxLength);
        Add<Arrecadacao, ArrecadacaoValueConverter>(builder, ArrecadacaoValueConverter.MaxLength);
        Add<ChaveAcesso, ChaveAcessoValueConverter>(builder, ChaveAcessoValueConverter.MaxLength);
        Add<Cns, CnsValueConverter>(builder, CnsValueConverter.MaxLength);
        return builder;
    }

    private static void Add<T, TConverter>(ModelConfigurationBuilder builder, int maxLength)
        where T : struct
        where TConverter : ValueConverter
    {
        builder.Properties<T>()
            .HaveConversion<TConverter>()
            .HaveMaxLength(maxLength)
            .AreUnicode(false);
    }
}
