using System.Globalization;

namespace BrDocs;

/// <summary>
/// CNS — the Cartão Nacional de Saúde number, the SUS (Sistema Único de Saúde) health-card
/// identifier managed by DATASUS.
/// </summary>
/// <remarks>
/// <para>
/// A CNS has 15 digits and is formatted as "NNN NNNN NNNN NNNN" (e.g. <c>123 4567 8901 0000</c>).
/// The first digit selects the rule:
/// </para>
/// <list type="bullet">
/// <item><description>
/// <b>Definitive</b> numbers start with 1 or 2 and are derived from their first 11 digits (the
/// "PIS" part): <c>soma = Σ d[i] × (15 − i)</c> for <c>i = 0..10</c>, <c>dv = 11 − soma % 11</c>
/// (11 becomes 0). When <c>dv</c> is 10, 2 is added to <c>soma</c>, <c>dv</c> is recomputed and the
/// number is <c>PIS + "001" + dv</c>; otherwise it is <c>PIS + "000" + dv</c>. The value is valid
/// only when it equals the number rebuilt this way.
/// </description></item>
/// <item><description>
/// <b>Provisional</b> numbers start with 7, 8 or 9 and are valid when the weighted sum of all 15
/// digits with the weights 15, 14, …, 1 is divisible by 11.
/// </description></item>
/// </list>
/// <para>
/// Both rules are the <c>validaCns</c> and <c>validaCnsProv</c> routines published by the ANS in
/// "Algoritmos Aplicativo de carga SIB-XML", item 4 (CNS). That routine accepts a value satisfying
/// either rule regardless of its first digit; BrDocs applies the DATASUS convention that ties
/// each rule to its first digits, so numbers starting with 0 or 3–6 are always invalid, and a
/// number starting with 1 or 2 that satisfies only the provisional sum is rejected.
/// </para>
/// <para>
/// The 5th digit has weight 11 in both rules, so it never affects validity: changing only that
/// digit always yields another valid number. Every other single-digit substitution is detected.
/// </para>
/// <para>
/// Input may be formatted or not: dots, dashes, slashes and spaces are ignored; any other
/// character makes the value invalid. All formatting is culture-invariant.
/// </para>
/// <para>
/// The default value <see langword="default"/>/<see langword="new Cns()"/> represents 15 zeros,
/// which is never a valid CNS.
/// </para>
/// </remarks>
[System.ComponentModel.TypeConverter(typeof(DocumentTypeConverter<Cns>))]
public readonly record struct Cns : IEquatable<Cns>, ISpanFormattable, ISpanParsable<Cns>
{
    private const int DigitsLength = 15;
    private const int FormattedLength = 18;
    private const int PisLength = 11;

    // The 15 digits as a single decimal-packed value; leading zeros are preserved by formatting.
    private readonly long _digits;

    private Cns(long digits) => _digits = digits;

    /// <summary>Determines whether the given text represents a valid CNS (definitive or provisional).</summary>
    /// <param name="value">
    /// Formatted or unformatted CNS text; dots, dashes, slashes and spaces are ignored.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the text has exactly 15 digits, starts with 1, 2, 7, 8 or 9 and
    /// satisfies the rule for its first digit.
    /// </returns>
    /// <remarks>This method performs no allocations.</remarks>
    public static bool IsValid(ReadOnlySpan<char> value)
    {
        Span<char> digits = stackalloc char[DigitsLength];
        return TryValidate(value, digits);
    }

    /// <summary>Attempts to parse a CNS, formatted or not.</summary>
    /// <param name="value">The text to parse; dots, dashes, slashes and spaces are ignored.</param>
    /// <param name="result">The parsed CNS when valid; <see langword="default"/> otherwise.</param>
    /// <returns><see langword="true"/> when the text is a valid CNS.</returns>
    /// <remarks>This method performs no allocations.</remarks>
    public static bool TryParse(ReadOnlySpan<char> value, out Cns result)
    {
        Span<char> digits = stackalloc char[DigitsLength];
        if (!TryValidate(value, digits))
        {
            result = default;
            return false;
        }
        result = new Cns(PackDigits(digits));
        return true;
    }

    /// <summary>Parses a CNS, throwing when the text is not valid.</summary>
    /// <param name="value">The text to parse; dots, dashes, slashes and spaces are ignored.</param>
    /// <returns>The parsed CNS.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">The text is not a valid CNS.</exception>
    public static Cns Parse(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return ParseCore(value.AsSpan());
    }

    /// <summary>Parses a CNS from a character span, throwing when the text is not valid.</summary>
    /// <param name="s">The text to parse; dots, dashes, slashes and spaces are ignored.</param>
    /// <param name="provider">Ignored; CNS parsing is culture-invariant.</param>
    /// <returns>The parsed CNS.</returns>
    /// <exception cref="FormatException">The text is not a valid CNS.</exception>
    public static Cns Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => ParseCore(s);

    /// <inheritdoc cref="Parse(string)"/>
    static Cns IParsable<Cns>.Parse(string s, IFormatProvider? provider) => Parse(s);

    /// <summary>
    /// Attempts to parse a CNS from a string. Returns <see langword="false"/> for a
    /// <see langword="null"/> input; see <see cref="TryParse(ReadOnlySpan{char}, out Cns)"/>.
    /// </summary>
    static bool IParsable<Cns>.TryParse(string? s, IFormatProvider? provider, out Cns result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s.AsSpan(), out result);
    }

    /// <summary>Attempts to parse a CNS from a character span; see <see cref="TryParse(ReadOnlySpan{char}, out Cns)"/>.</summary>
    /// <param name="s">The text to parse; dots, dashes, slashes and spaces are ignored.</param>
    /// <param name="provider">Ignored; CNS parsing is culture-invariant.</param>
    /// <param name="result">The parsed CNS when valid; <see langword="default"/> otherwise.</param>
    /// <returns><see langword="true"/> when the text is a valid CNS.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out Cns result) => TryParse(s, out result);

    /// <summary>Returns the CNS formatted as "NNN NNNN NNNN NNNN".</summary>
    /// <returns>The formatted CNS, e.g. "123 4567 8901 0000".</returns>
    public override string ToString() => string.Create(FormattedLength, this, static (buffer, state) => state.Write(buffer, formatted: true));

    /// <summary>Formats the CNS.</summary>
    /// <param name="format">
    /// "G" (or an empty/<see langword="null"/> format) produces "NNN NNNN NNNN NNNN";
    /// "N" produces the 15 digits only. Matching is case-insensitive.
    /// </param>
    /// <returns>The formatted CNS.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is neither "G" nor "N".</exception>
    public string ToString(string? format) => ToString(format, CultureInfo.InvariantCulture);

    /// <summary>Formats the CNS; see <see cref="ToString(string?)"/>.</summary>
    /// <param name="format">"G"/empty/<see langword="null"/> formatted, "N" digits only.</param>
    /// <param name="formatProvider">Ignored; CNS formatting is culture-invariant.</param>
    /// <returns>The formatted CNS.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is neither "G" nor "N".</exception>
    public string ToString(string? format, IFormatProvider? formatProvider) => ResolveFormat(format)
        ? ToString()
        : string.Create(DigitsLength, this, static (buffer, state) => state.Write(buffer, formatted: false));

    /// <summary>Writes the CNS into a character span.</summary>
    /// <param name="destination">The destination buffer.</param>
    /// <param name="charsWritten">
    /// The number of characters written; <c>0</c> when the method returns <see langword="false"/>.
    /// </param>
    /// <param name="format">"G"/empty for "NNN NNNN NNNN NNNN"; "N" for the digits only.</param>
    /// <param name="provider">Ignored; CNS formatting is culture-invariant.</param>
    /// <returns>
    /// <see langword="false"/> when <paramref name="destination"/> is too small for the output.
    /// </returns>
    /// <exception cref="FormatException"><paramref name="format"/> is neither "G" nor "N".</exception>
    /// <remarks>This method performs no allocations.</remarks>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        bool formatted = ResolveFormat(format);
        int requiredLength = formatted ? FormattedLength : DigitsLength;
        if (destination.Length < requiredLength)
        {
            charsWritten = 0;
            return false;
        }
        charsWritten = Write(destination, formatted);
        return true;
    }

    /// <summary>
    /// Returns <see langword="true"/> for a definitive CNS (first digit 1 or 2), derived from the
    /// holder's 11-digit PIS-style base.
    /// </summary>
    public bool IsDefinitive => FirstDigit is 1 or 2;

    /// <summary>Returns <see langword="true"/> for a provisional CNS (first digit 7, 8 or 9).</summary>
    public bool IsProvisional => FirstDigit is 7 or 8 or 9;

    /// <summary>Generates a random valid definitive CNS (first digit 1 or 2), useful for tests and fake data.</summary>
    /// <param name="rng">Optional source of randomness; defaults to <see cref="Random.Shared"/>.</param>
    /// <returns>A definitive CNS built from a random 11-digit base with the official rule.</returns>
    public static Cns Generate(Random? rng = null)
    {
        Random random = rng ?? Random.Shared;
        Span<char> digits = stackalloc char[DigitsLength];
        digits[0] = (char)('1' + random.Next(2));
        for (int i = 1; i < PisLength; i++)
        {
            digits[i] = (char)('0' + random.Next(10));
        }
        WriteDefinitiveSuffix(digits);
        return new Cns(PackDigits(digits));
    }

    /// <summary>Generates a random valid provisional CNS (first digit 7, 8 or 9), useful for tests and fake data.</summary>
    /// <param name="rng">Optional source of randomness; defaults to <see cref="Random.Shared"/>.</param>
    /// <returns>A provisional CNS whose weighted sum is divisible by 11.</returns>
    public static Cns GenerateProvisional(Random? rng = null)
    {
        Random random = rng ?? Random.Shared;
        Span<char> digits = stackalloc char[DigitsLength];
        int last;
        do
        {
            digits[0] = (char)('7' + random.Next(3));
            for (int i = 1; i < DigitsLength - 1; i++)
            {
                digits[i] = (char)('0' + random.Next(10));
            }
            // The last digit has weight 1: it must cancel the remainder of the other 14.
            last = (11 - WeightedSum(digits[..(DigitsLength - 1)]) % 11) % 11;
        }
        while (last == 10);
        digits[DigitsLength - 1] = (char)('0' + last);
        return new Cns(PackDigits(digits));
    }

    private int FirstDigit => (int)(_digits / 100_000_000_000_000L);

    private static bool TryValidate(ReadOnlySpan<char> value, Span<char> digits)
    {
        if (!DocumentText.TryNormalizeDigits(value, digits, out int written) || written != DigitsLength)
        {
            return false;
        }
        if (digits[0] is '7' or '8' or '9')
        {
            return WeightedSum(digits) % 11 == 0;
        }
        if (digits[0] is not ('1' or '2'))
        {
            return false;
        }
        Span<char> expected = stackalloc char[DigitsLength];
        digits[..PisLength].CopyTo(expected);
        WriteDefinitiveSuffix(expected);
        return expected.SequenceEqual(digits);
    }

    // Writes "000" + dv (or "001" + dv when the first DV is 10) after the 11-digit base.
    private static void WriteDefinitiveSuffix(Span<char> digits)
    {
        int sum = WeightedSum(digits[..PisLength]);
        int dv = 11 - sum % 11;
        if (dv == 11)
        {
            dv = 0;
        }
        char marker = '0';
        if (dv == 10)
        {
            sum += 2;
            dv = 11 - sum % 11;
            marker = '1';
        }
        digits[11] = '0';
        digits[12] = '0';
        digits[13] = marker;
        digits[14] = (char)('0' + dv);
    }

    // Σ digit × (15 − i): weights 15, 14, … over the given leading digits.
    private static int WeightedSum(ReadOnlySpan<char> digits)
    {
        int sum = 0;
        for (int i = 0; i < digits.Length; i++)
        {
            sum += (digits[i] - '0') * (DigitsLength - i);
        }
        return sum;
    }

    private static Cns ParseCore(ReadOnlySpan<char> value)
    {
        Span<char> digits = stackalloc char[DigitsLength];
        if (!TryValidate(value, digits))
        {
            throw new FormatException($"'{DocumentText.Preview(value, mask: true)}' is not a valid CNS (Cartão Nacional de Saúde).");
        }
        return new Cns(PackDigits(digits));
    }

    private static bool ResolveFormat(ReadOnlySpan<char> format) => format.Length switch
    {
        0 => true,
        1 when format[0] is 'G' or 'g' => true,
        1 when format[0] is 'N' or 'n' => false,
        _ => throw new FormatException($"Format '{DocumentText.Preview(format)}' is not valid for a CNS; use \"G\" (formatted) or \"N\" (digits only)."),
    };

    private static long PackDigits(ReadOnlySpan<char> digits)
    {
        long packed = 0;
        foreach (char c in digits)
        {
            packed = packed * 10 + (c - '0');
        }
        return packed;
    }

    private int Write(Span<char> destination, bool formatted)
    {
        long value = _digits;
        Span<char> digits = stackalloc char[DigitsLength];
        for (int i = DigitsLength - 1; i >= 0; i--)
        {
            digits[i] = (char)('0' + value % 10);
            value /= 10;
        }
        if (!formatted)
        {
            digits.CopyTo(destination);
            return DigitsLength;
        }
        digits[..3].CopyTo(destination);
        destination[3] = ' ';
        digits[3..7].CopyTo(destination[4..]);
        destination[8] = ' ';
        digits[7..11].CopyTo(destination[9..]);
        destination[13] = ' ';
        digits[11..15].CopyTo(destination[14..]);
        return FormattedLength;
    }
}
