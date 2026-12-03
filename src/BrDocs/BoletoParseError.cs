namespace BrDocs;

/// <summary>
/// Why a boleto or arrecadação code failed validation — reported by
/// <see cref="Boleto.TryParse(ReadOnlySpan{char}, out Boleto, out BoletoError)"/> and
/// <see cref="Arrecadacao.TryParse(ReadOnlySpan{char}, out Arrecadacao, out BoletoError)"/>.
/// </summary>
public enum BoletoParseError
{
    /// <summary>The code is valid.</summary>
    None = 0,

    /// <summary>The text holds a character other than digits and the ignored punctuation (<c>. - /</c> and space).</summary>
    InvalidCharacter,

    /// <summary>
    /// The number of digits is neither the código de barras (44) nor the linha digitável length
    /// (47 for boletos, 48 for arrecadação).
    /// </summary>
    InvalidLength,

    /// <summary>
    /// A field check digit of the linha digitável is wrong; <see cref="BoletoError.Field"/> says which
    /// (1–3 for boletos, 1–4 for arrecadação blocks).
    /// </summary>
    FieldCheckDigit,

    /// <summary>The general check digit (position 5 of the barcode; field 4 of a boleto linha) is wrong.</summary>
    GeneralCheckDigit,

    /// <summary>
    /// An arrecadação code does not start with the product identifier <c>8</c> or its value
    /// identifier (third digit) is not 6–9.
    /// </summary>
    InvalidSegment,
}

/// <summary>
/// The reason a boleto or arrecadação code is invalid, precise enough to tell a user which block of
/// the linha digitável was mistyped.
/// </summary>
/// <param name="Code">The failure; <see cref="BoletoParseError.None"/> for a valid code.</param>
/// <param name="Field">
/// For <see cref="BoletoParseError.FieldCheckDigit"/>, the 1-based field (boleto 1–3) or block
/// (arrecadação 1–4) of the linha digitável; for <see cref="BoletoParseError.GeneralCheckDigit"/> on
/// a boleto linha, 4 (the FEBRABAN "campo 4"); otherwise 0.
/// </param>
/// <param name="Message">A human-readable description; empty for a valid code.</param>
public readonly record struct BoletoError(BoletoParseError Code, int Field, string Message)
{
    /// <summary>Whether this value describes a valid code (no error).</summary>
    public bool IsValid => Code == BoletoParseError.None;

    /// <summary>Classifies text that <see cref="DocumentText.TryNormalizeDigits"/> rejected.</summary>
    internal static BoletoParseError ClassifyRejectedText(ReadOnlySpan<char> value)
    {
        foreach (char c in value)
        {
            if (!DocumentText.IsIgnored(c) && !char.IsAsciiDigit(c))
            {
                return BoletoParseError.InvalidCharacter;
            }
        }
        return BoletoParseError.InvalidLength;
    }
}
