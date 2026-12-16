using System.Text;

namespace BrDocs;

/// <summary>
/// Normalization of the BR Code text fields: field 59 (merchant name), field 60 (merchant city)
/// and the free-text fields (26-02 infoAdicional, 62 sub-fields). Diacritics are stripped, the
/// optional uppercasing is applied, maximum lengths are enforced, and every character is mapped
/// into the single-byte EMV/BCB character set so that TLV lengths and the CRC describe the same
/// bytes that a QR writer emits.
/// </summary>
/// <remarks>
/// The EMV® QRCPS-MPM common character set limits these fields to simple text; the Banco
/// Central do Brasil examples ("Fulano de Tal", "BRASILIA", "SAO PAULO") confirm that accented
/// characters are expected to be normalized away, as Pix wallets reject diacritics in fields 59
/// and 60. Precomposed Latin accented letters with an ASCII base are mapped to that base and
/// combining diacritical marks (U+0300–U+036F) are dropped, so both "São Paulo" and
/// "S\u0303ao Paulo" normalize to "Sao Paulo". Letters without a single-letter ASCII base
/// (Æ, Ð, Ø, Þ, ß) are rejected, as are the multiplication and division signs.
/// <para>
/// Name and city are EMV QRCPS-MPM "ans" fields: fields 59 and 60 may carry every printable
/// ASCII character (0x20–0x7E), including punctuation such as ".", "&amp;", "-" and "/". A value
/// of only spaces is still rejected because it carries no merchant identity. Free-text fields
/// use the same printable ASCII set (the BCB manual's "conjunto livre de caracteres").
/// </para>
/// </remarks>
internal static class PixText
{
    /// <summary>The maximum length of the merchant name, field 59 (EMV QRCPS-MPM: max 25).</summary>
    internal const int MaxNameLength = 25;

    /// <summary>The maximum length of the merchant city, field 60 (EMV QRCPS-MPM: max 15).</summary>
    internal const int MaxCityLength = 15;

    /// <summary>
    /// Normalizes <paramref name="source"/> into <paramref name="destination"/>: combining marks
    /// are dropped, precomposed accented letters are mapped to their base letter, the value is
    /// optionally uppercased, and the result must hold 1..<paramref name="maxLength"/> printable
    /// ASCII characters (0x20–0x7E), at least one of which is not a space.
    /// </summary>
    /// <param name="source">The raw merchant name or city text.</param>
    /// <param name="maxLength">The maximum accepted length (25 for names, 15 for cities).</param>
    /// <param name="uppercase">When <see langword="true"/>, ASCII letters are uppercased.</param>
    /// <param name="destination">The destination buffer; sized to <paramref name="maxLength"/>.</param>
    /// <param name="written">The number of characters written; <c>0</c> when <see langword="false"/>.</param>
    /// <returns>
    /// <see langword="false"/> when the text is empty, holds only spaces, holds a character
    /// outside the printable ASCII set, or does not fit within <paramref name="maxLength"/> after
    /// normalization.
    /// </returns>
    /// <remarks>This method performs no allocations.</remarks>
    internal static bool TryNormalize(ReadOnlySpan<char> source, int maxLength, bool uppercase, Span<char> destination, out int written)
    {
        written = 0;
        bool hasContent = false;
        foreach (char c in source)
        {
            if (c is >= '\u0300' and <= '\u036F')
            {
                // Combining diacritical mark: dropped, so decomposed input also normalizes.
                continue;
            }
            char mapped = MapChar(c);
            if (mapped == '\0')
            {
                written = 0;
                return false;
            }
            if (written >= destination.Length || written >= maxLength)
            {
                written = 0;
                return false;
            }
            if (mapped != ' ')
            {
                hasContent = true;
            }
            destination[written++] = uppercase && mapped is >= 'a' and <= 'z' ? (char)(mapped - 32) : mapped;
        }
        // A name/city of only spaces is not a value: it must contain at least one visible character.
        return hasContent;
    }

    /// <summary>
    /// The <see cref="PixTextPolicy.Truncate"/> normalization: combining marks are dropped,
    /// precomposed accented letters map to their base letter, every other character outside
    /// printable ASCII becomes a space, runs of spaces collapse, leading and trailing spaces are
    /// removed and the text is cut to <paramref name="maxLength"/> without a trailing space.
    /// </summary>
    /// <returns><see langword="false"/> only when no visible character remains.</returns>
    /// <remarks>This method performs no allocations.</remarks>
    internal static bool TryNormalizeTruncating(ReadOnlySpan<char> source, int maxLength, bool uppercase, Span<char> destination, out int written)
    {
        int limit = Math.Min(maxLength, destination.Length);
        written = 0;
        bool pendingSpace = false;
        foreach (char c in source)
        {
            if (c is >= '\u0300' and <= '\u036F')
            {
                continue;
            }
            char mapped = MapChar(c);
            if (mapped is '\0' or ' ')
            {
                // Leading spaces are dropped; inner runs collapse into one pending space.
                pendingSpace = written > 0;
                continue;
            }
            if (pendingSpace)
            {
                // The space is only worth writing if a visible character still fits after it.
                if (written + 2 > limit)
                {
                    break;
                }
                destination[written++] = ' ';
                pendingSpace = false;
            }
            if (written >= limit)
            {
                break;
            }
            destination[written++] = uppercase && mapped is >= 'a' and <= 'z' ? (char)(mapped - 32) : mapped;
        }
        return written > 0;
    }

    /// <summary>
    /// Normalizes free text (field 26-02 and field 62 sub-fields) into the single-byte character
    /// set: diacritics are stripped, ASCII printable characters (0x20–0x7E) are kept as-is and
    /// every other character is rejected. The result is non-empty and fits the destination.
    /// </summary>
    /// <remarks>This method performs no allocations.</remarks>
    internal static bool TryNormalizeFreeText(ReadOnlySpan<char> source, Span<char> destination, out int written)
    {
        written = 0;
        foreach (char c in source)
        {
            if (c is >= '\u0300' and <= '\u036F')
            {
                continue;
            }
            char mapped = MapChar(c);
            if (mapped == '\0' || written >= destination.Length)
            {
                written = 0;
                return false;
            }
            destination[written++] = mapped;
        }
        return written > 0;
    }

    /// <summary>
    /// Validates that already-encoded free text uses only single-byte printable ASCII — the
    /// invariant that <see cref="TryNormalizeFreeText"/> establishes when the builder emits it.
    /// </summary>
    /// <remarks>This method performs no allocations.</remarks>
    internal static bool IsAllowedFreeText(ReadOnlySpan<char> value)
    {
        foreach (char c in value)
        {
            if (c is < '\u0020' or > '\u007E')
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Validates an already-encoded merchant name/city: printable ASCII with at least one visible
    /// character (mirrors <see cref="TryNormalize"/> without uppercasing). EMV QRCPS-MPM defines
    /// fields 59 and 60 as "ans" (alphanumeric special), so punctuation is valid at parse time.
    /// </summary>
    /// <remarks>This method performs no allocations.</remarks>
    internal static bool IsAllowedText(ReadOnlySpan<char> value)
    {
        bool hasContent = false;
        foreach (char c in value)
        {
            if (c is < '\u0020' or > '\u007E')
            {
                return false;
            }
            if (c != ' ')
            {
                hasContent = true;
            }
        }
        return hasContent;
    }

    /// <summary>
    /// Maps one name/city input character to its normalized form: printable ASCII (0x20–0x7E)
    /// passes through; precomposed Latin accented letters map to their ASCII base letter; everything
    /// else maps to '\0' (invalid).
    /// </summary>
    private static char MapChar(char c)
        => c is >= '\u0020' and <= '\u007E'
            ? c
            : MapAccentedLetter(c);

    /// <summary>Maps a precomposed Latin accented letter to its single-letter ASCII base.</summary>
    private static char MapAccentedLetter(char c)
    {
        if (c < '\u00C0' || c > '\u00FF')
        {
            return c switch
            {
                >= '\u0100' and <= '\u024F' => LatinDecomposition.Extended[c - '\u0100'],
                >= '\u1E00' and <= '\u1EFF' => LatinDecomposition.Additional[c - '\u1E00'],
                _ => '\0',
            };
        }
        // U+00C0..U+00FF: the precomposed Latin-1 supplement letters. Accented vowels, Ç/ç and
        // Ñ/ñ map to their base letter; Æ Ð × Ø Þ ß ð ÷ ø þ have no single-letter ASCII base and
        // are rejected.
        return c switch
        {
            >= '\u00C0' and <= '\u00C5' => 'A',  // À Á Â Ã Ä Å
            '\u00C7' => 'C',                     // Ç
            >= '\u00C8' and <= '\u00CB' => 'E',  // È É Ê Ë
            >= '\u00CC' and <= '\u00CF' => 'I',  // Ì Í Î Ï
            '\u00D1' => 'N',                     // Ñ
            >= '\u00D2' and <= '\u00D6' => 'O',  // Ò Ó Ô Õ Ö
            >= '\u00D9' and <= '\u00DC' => 'U',  // Ù Ú Û Ü
            '\u00DD' => 'Y',                     // Ý
            >= '\u00E0' and <= '\u00E5' => 'a',  // à á â ã ä å
            '\u00E7' => 'c',                     // ç
            >= '\u00E8' and <= '\u00EB' => 'e',  // è é ê ë
            >= '\u00EC' and <= '\u00EF' => 'i',  // ì í î ï
            '\u00F1' => 'n',                     // ñ
            >= '\u00F2' and <= '\u00F6' => 'o',  // ò ó ô õ ö
            >= '\u00F9' and <= '\u00FC' => 'u',  // ù ú û ü
            '\u00FD' or '\u00FF' => 'y',          // ý ÿ
            _ => '\0',
        };
    }

    private static class LatinDecomposition
    {
        internal static readonly char[] Extended = BuildMap('\u0100', '\u024F');
        internal static readonly char[] Additional = BuildMap('\u1E00', '\u1EFF');

        private static char[] BuildMap(char first, char last)
        {
            // Unicode UAX #15 Form D. Cache this bounded set so validation and
            // builders never allocate in proportion to the input text.
            char[] map = new char[last - first + 1];
            for (int index = 0; index < map.Length; index++)
            {
                string decomposed = new string((char)(first + index), 1).Normalize(NormalizationForm.FormD);
                if (decomposed.Length > 1 && char.IsAsciiLetter(decomposed[0])
                    && decomposed.AsSpan(1).IndexOfAnyExceptInRange('\u0300', '\u036F') < 0)
                {
                    map[index] = decomposed[0];
                }
            }
            return map;
        }
    }
}
