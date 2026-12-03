namespace BrDocs;

/// <summary>
/// How <see cref="PixPayload.CreateStatic(string, string, string, PixTextPolicy)"/>,
/// <see cref="PixPayload.CreateDynamic(string, string, string, PixTextPolicy)"/> and the
/// builder's <c>WithName</c>/<c>WithCity</c> treat a merchant name (field 59, max 25) or city
/// (field 60, max 15) that does not fit the BR Code as given.
/// </summary>
public enum PixTextPolicy
{
    /// <summary>
    /// Diacritics are stripped; any other character outside printable ASCII, or text longer than
    /// the field allows, throws <see cref="ArgumentException"/>. The default.
    /// </summary>
    Strict = 0,

    /// <summary>
    /// Sanitizes instead of throwing: diacritics are stripped, every other character outside
    /// printable ASCII becomes a space, runs of spaces collapse to one, the text is trimmed and
    /// then cut to the field length without leaving a trailing space
    /// (<c>"SÃO JOSÉ DOS CAMPOS"</c> → <c>"SAO JOSE DOS CA"</c>). Text with nothing printable left
    /// still throws <see cref="ArgumentException"/>.
    /// </summary>
    Truncate = 1,
}
