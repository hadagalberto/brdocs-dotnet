using Microsoft.AspNetCore.OpenApi;

namespace BrDocs.OpenApi;

/// <summary>Registers the BrDocs schema transformer on <see cref="OpenApiOptions"/>.</summary>
public static class BrDocsOpenApiOptionsExtensions
{
    /// <summary>
    /// Describes every BrDocs value object as a JSON string, the way the <c>BrDocs.Json</c>
    /// converters read and write it: <c>{"type": "string", "pattern": ..., "example": ...}</c>
    /// with no properties. Without it the generator reflects over the struct and documents an
    /// object (for <see cref="Cpf"/>, one with a <c>fiscalRegion</c> property).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Covered types (and their <see cref="Nullable{T}"/> counterparts, which also allow
    /// <c>null</c>): <see cref="Cpf"/>, <see cref="Cnpj"/>, <see cref="Cep"/>, <see cref="Pis"/>,
    /// <see cref="TituloEleitor"/>, <see cref="Cnh"/>, <see cref="Renavam"/>, <see cref="Placa"/>,
    /// <see cref="TelefoneBr"/>, <see cref="Boleto"/>, <see cref="Arrecadacao"/>,
    /// <see cref="ChaveAcesso"/> and <see cref="Cns"/>.
    /// </para>
    /// <para>
    /// The pattern accepts the formatted form (the example) and the digits-only form. It checks
    /// the shape only; check digits are validated by the BrDocs parsers.
    /// </para>
    /// <para>
    /// <see cref="InscricaoEstadual"/> (serialized as an object with its UF) and
    /// <see cref="PixPayload"/> keep the generator's default schema.
    /// </para>
    /// </remarks>
    /// <param name="options">The options passed to <c>AddOpenApi</c>.</param>
    /// <returns>The same <paramref name="options"/>, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options"/> is <see langword="null"/>.</exception>
    public static OpenApiOptions AddBrDocsSchemas(this OpenApiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.AddSchemaTransformer(BrDocsSchemaTransformer.Instance);
    }
}
