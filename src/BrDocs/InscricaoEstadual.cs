using System.Globalization;

namespace BrDocs;

/// <summary>
/// Inscrição Estadual (IE) — the state taxpayer registration number issued by the SEFAZ of each of
/// the 27 Brazilian federative units for ICMS purposes.
/// </summary>
/// <remarks>
/// <para>
/// Every UF has its own length, prefix and check-digit (DV) rule, so an IE is only meaningful
/// together with its <see cref="BrDocs.Uf"/>: the same digits can be valid in one UF and invalid in
/// another. The rules implemented here are the "roteiros de crítica da inscrição estadual"
/// published by the state tax administrations on the SINTEGRA portal
/// (<c>http://www.sintegra.gov.br/insc_est.html</c>, one page per UF), complemented by the
/// SEFAZ-GO roteiro for Goiás. Accepted forms per UF:
/// </para>
/// <list type="table">
/// <listheader><term>UF</term><description>Digits, prefix and DV rule</description></listheader>
/// <item><term>AC</term><description>13 digits starting with <c>01</c>; two mod-11 DVs.</description></item>
/// <item><term>AL</term><description>9 digits starting with <c>24</c>; DV = (sum × 10) mod 11, 10 → 0.</description></item>
/// <item><term>AM</term><description>9 digits; mod 11 with weights 9–2 (sum &lt; 11 → DV = 11 − sum).</description></item>
/// <item><term>AP</term><description>9 digits starting with <c>03</c>; mod 11 with the range-dependent constants <c>p</c>/<c>d</c>.</description></item>
/// <item><term>BA</term><description>8 or 9 digits; two DVs by mod 10 or mod 11 depending on the first (8 digits) or second (9 digits) digit.</description></item>
/// <item><term>CE, ES, PB, PI, SC, SE</term><description>9 digits; mod 11 with weights 9–2.</description></item>
/// <item><term>DF</term><description>13 digits; two mod-11 DVs.</description></item>
/// <item><term>GO</term><description>9 digits starting with <c>10</c>, <c>11</c>, <c>15</c> or <c>20</c>–<c>29</c>; mod 11 with the 10103105–10119997 rule and the 11094402 exception.</description></item>
/// <item><term>MA</term><description>9 digits starting with <c>12</c>; mod 11.</description></item>
/// <item><term>MG</term><description>13 digits; first DV by the digit-sum rule, second by mod 11.</description></item>
/// <item><term>MS</term><description>9 digits starting with <c>28</c> or <c>50</c>; mod 11.</description></item>
/// <item><term>MT</term><description>11 digits; mod 11 with weights 3, 2, 9–2.</description></item>
/// <item><term>PA</term><description>9 digits starting with <c>15</c> or <c>75</c>–<c>79</c>; mod 11.</description></item>
/// <item><term>PE</term><description>9 digits (eFisco, two DVs) or 14 digits (legacy CACEPE, one DV).</description></item>
/// <item><term>PR</term><description>10 digits; two mod-11 DVs.</description></item>
/// <item><term>RJ</term><description>8 digits; mod 11 with weights 2, 7–2.</description></item>
/// <item><term>RN</term><description>9 or 10 digits starting with <c>20</c>; DV = (sum × 10) mod 11, 10 → 0.</description></item>
/// <item><term>RO</term><description>9 digits (before 01/08/2000; the DV covers only digits 4–8) or 14 digits.</description></item>
/// <item><term>RR</term><description>9 digits starting with <c>24</c>; mod 9 with weights 1–8.</description></item>
/// <item><term>RS</term><description>10 digits; mod 11 with weights 2, 9–2.</description></item>
/// <item><term>SP</term><description>12 digits (industry and commerce, DVs at positions 9 and 12) or <c>P</c> + 12 digits (rural producer, DV at position 10).</description></item>
/// <item><term>TO</term><description>11 digits (3rd–4th digits <c>01</c>, <c>02</c>, <c>03</c> or <c>99</c>, excluded from the DV) or 9 digits (the same number without those two digits).</description></item>
/// </list>
/// <para>
/// Input may be formatted or not: dots, dashes, slashes and spaces are ignored; for SP the rural
/// producer prefix <c>P</c> (any case) must be the first significant character. Any other character
/// makes the value invalid. Sequences of one repeated digit (such as <c>000000000</c>) are rejected:
/// several of the formulas accept them arithmetically but they are never issued.
/// </para>
/// <para>
/// <b>ISENTO.</b> Fiscal documents use the literal <c>ISENTO</c> (exempt) in the IE field of
/// taxpayers without a registration. <see cref="TryParse(ReadOnlySpan{char}, Uf, out InscricaoEstadual)"/>
/// and <see cref="Parse(string, Uf)"/> accept it (case-insensitive, surrounding whitespace ignored)
/// for any UF and return a value with <see cref="IsIsento"/> set. <see cref="IsValid(ReadOnlySpan{char}, Uf)"/>
/// does <em>not</em> accept it — <c>ISENTO</c> is not a registration number — unless the
/// <see cref="IsValid(ReadOnlySpan{char}, Uf, bool)"/> overload is called with
/// <c>allowIsento: true</c>.
/// </para>
/// <para>
/// A correct DV proves only that the number is well formed, not that the registration exists or is
/// active; that requires a query to the SEFAZ (CCC/SINTEGRA). As with every mod-11 scheme that folds
/// remainders 0 and 1 (or 10 and 11) into the same DV, a few single-digit typos cannot be detected
/// by the official formulas, and digits outside the DV computation (the RO legacy municipality code,
/// the TO type digits, the last three digits of the SP rural number) are not protected at all.
/// </para>
/// <para>
/// <see cref="ToString()"/> uses the presentation shown in each UF's roteiro (for example
/// <c>110.042.490.114</c> for SP and <c>062.307.904/0081</c> for MG); UFs whose roteiro shows no
/// punctuation are rendered as plain digits. The "N" format returns the digits only (keeping the
/// <c>P</c> of SP rural numbers). All formatting is culture-invariant.
/// </para>
/// <para>
/// The default value <see langword="default"/>/<see langword="new InscricaoEstadual()"/> has no
/// digits and an undefined <see cref="Uf"/> (0); it is never the result of a successful parse and
/// formats as an empty string.
/// </para>
/// </remarks>
public readonly record struct InscricaoEstadual : IEquatable<InscricaoEstadual>, ISpanFormattable
{
    private const int MaxDigits = 14;
    private const string IsentoText = "ISENTO";
    private const byte IsentoFlag = 1;
    private const byte RuralFlag = 2;

    // Weights, left to right, exactly as printed in the SINTEGRA roteiros.
    private static readonly int[] s_w8 = { 9, 8, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_w9 = { 10, 9, 8, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_acDf1 = { 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_acDf2 = { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_mg2 = { 3, 2, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_mt = { 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_pe1 = { 8, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_peCacepe = { 5, 4, 3, 2, 1, 9, 8, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_pr1 = { 3, 2, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_pr2 = { 4, 3, 2, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_rj = { 2, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_roOld = { 6, 5, 4, 3, 2 };
    private static readonly int[] s_roNew = { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_rr = { 1, 2, 3, 4, 5, 6, 7, 8 };
    private static readonly int[] s_rs = { 2, 9, 8, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_sp1 = { 1, 3, 4, 5, 6, 7, 8, 10 };
    private static readonly int[] s_sp2 = { 3, 2, 10, 9, 8, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_ba8 = { 8, 7, 6, 5, 4, 3, 2 };
    private static readonly int[] s_ba9 = { 9, 8, 7, 6, 5, 4, 3, 2 };

    // The significant digits as a single decimal-packed value; leading zeros are restored from _length.
    private readonly long _digits;
    private readonly Uf _uf;
    private readonly byte _length;
    private readonly byte _flags;

    private InscricaoEstadual(long digits, Uf uf, int length, byte flags)
    {
        _digits = digits;
        _uf = uf;
        _length = (byte)length;
        _flags = flags;
    }

    /// <summary>The federative unit that issued the registration.</summary>
    /// <value>The UF given to <see cref="Parse(string, Uf)"/>/<see cref="TryParse(ReadOnlySpan{char}, Uf, out InscricaoEstadual)"/>; <c>0</c> (undefined) for <see langword="default"/>.</value>
    public Uf Uf => _uf;

    /// <summary>Whether the value is the literal <c>ISENTO</c> (exempt taxpayer without a registration number).</summary>
    public bool IsIsento => (_flags & IsentoFlag) != 0;

    /// <summary>
    /// Determines whether the given text is a valid Inscrição Estadual of <paramref name="uf"/>.
    /// The literal <c>ISENTO</c> is rejected; see <see cref="IsValid(ReadOnlySpan{char}, Uf, bool)"/>.
    /// </summary>
    /// <param name="value">Formatted or unformatted IE text; dots, dashes, slashes and spaces are ignored.</param>
    /// <param name="uf">The federative unit whose rule applies.</param>
    /// <returns>
    /// <see langword="true"/> when the text has one of the lengths of <paramref name="uf"/>, its
    /// mandatory prefix (where the UF has one) and matching check digits.
    /// <see langword="false"/> for an undefined <paramref name="uf"/>.
    /// </returns>
    /// <remarks>This method performs no allocations.</remarks>
    public static bool IsValid(ReadOnlySpan<char> value, Uf uf) => IsValid(value, uf, allowIsento: false);

    /// <summary>Determines whether the given text is a valid Inscrição Estadual of <paramref name="uf"/>.</summary>
    /// <param name="value">Formatted or unformatted IE text; dots, dashes, slashes and spaces are ignored.</param>
    /// <param name="uf">The federative unit whose rule applies.</param>
    /// <param name="allowIsento">
    /// When <see langword="true"/>, the literal <c>ISENTO</c> (case-insensitive, surrounding
    /// whitespace ignored) is also accepted, as <see cref="TryParse(ReadOnlySpan{char}, Uf, out InscricaoEstadual)"/> does.
    /// </param>
    /// <returns><see langword="true"/> when the text is a valid IE of <paramref name="uf"/> (or ISENTO, when allowed).</returns>
    /// <remarks>This method performs no allocations.</remarks>
    public static bool IsValid(ReadOnlySpan<char> value, Uf uf, bool allowIsento)
    {
        if (!uf.IsDefined())
        {
            return false;
        }
        if (IsIsentoText(value))
        {
            return allowIsento;
        }
        Span<char> digits = stackalloc char[MaxDigits];
        return TryValidate(value, uf, digits, out _, out _);
    }

    /// <summary>Attempts to parse an Inscrição Estadual of <paramref name="uf"/>, formatted or not, or the literal <c>ISENTO</c>.</summary>
    /// <param name="value">The text to parse; dots, dashes, slashes and spaces are ignored.</param>
    /// <param name="uf">The federative unit whose rule applies.</param>
    /// <param name="result">The parsed IE when valid; <see langword="default"/> otherwise.</param>
    /// <returns><see langword="true"/> when the text is a valid IE of <paramref name="uf"/> or <c>ISENTO</c>.</returns>
    /// <remarks>This method performs no allocations.</remarks>
    public static bool TryParse(ReadOnlySpan<char> value, Uf uf, out InscricaoEstadual result)
    {
        if (!uf.IsDefined())
        {
            result = default;
            return false;
        }
        if (IsIsentoText(value))
        {
            result = new InscricaoEstadual(0, uf, 0, IsentoFlag);
            return true;
        }
        Span<char> digits = stackalloc char[MaxDigits];
        if (!TryValidate(value, uf, digits, out int length, out bool rural))
        {
            result = default;
            return false;
        }
        result = new InscricaoEstadual(PackDigits(digits[..length]), uf, length, rural ? RuralFlag : (byte)0);
        return true;
    }

    /// <summary>Attempts to parse an Inscrição Estadual of <paramref name="uf"/> from a string; see <see cref="TryParse(ReadOnlySpan{char}, Uf, out InscricaoEstadual)"/>.</summary>
    /// <param name="value">The text to parse; <see langword="null"/> returns <see langword="false"/>.</param>
    /// <param name="uf">The federative unit whose rule applies.</param>
    /// <param name="result">The parsed IE when valid; <see langword="default"/> otherwise.</param>
    /// <returns><see langword="true"/> when the text is a valid IE of <paramref name="uf"/> or <c>ISENTO</c>.</returns>
    public static bool TryParse(string? value, Uf uf, out InscricaoEstadual result)
    {
        if (value is null)
        {
            result = default;
            return false;
        }
        return TryParse(value.AsSpan(), uf, out result);
    }

    /// <summary>Parses an Inscrição Estadual of <paramref name="uf"/>, throwing when the text is not valid.</summary>
    /// <param name="value">The text to parse (or <c>ISENTO</c>); dots, dashes, slashes and spaces are ignored.</param>
    /// <param name="uf">The federative unit whose rule applies.</param>
    /// <returns>The parsed IE.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="uf"/> is not a defined member.</exception>
    /// <exception cref="FormatException">The text is not a valid IE of <paramref name="uf"/>.</exception>
    public static InscricaoEstadual Parse(string value, Uf uf)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Parse(value.AsSpan(), uf);
    }

    /// <summary>Parses an Inscrição Estadual of <paramref name="uf"/> from a character span, throwing when the text is not valid.</summary>
    /// <param name="value">The text to parse (or <c>ISENTO</c>); dots, dashes, slashes and spaces are ignored.</param>
    /// <param name="uf">The federative unit whose rule applies.</param>
    /// <returns>The parsed IE.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="uf"/> is not a defined member.</exception>
    /// <exception cref="FormatException">The text is not a valid IE of <paramref name="uf"/>.</exception>
    public static InscricaoEstadual Parse(ReadOnlySpan<char> value, Uf uf)
    {
        if (!uf.IsDefined())
        {
            throw new ArgumentOutOfRangeException(nameof(uf), uf, "Not a Brazilian federative unit.");
        }
        if (!TryParse(value, uf, out InscricaoEstadual result))
        {
            throw new FormatException($"'{DocumentText.Preview(value)}' is not a valid Inscrição Estadual for {uf.ToAbbreviation()}.");
        }
        return result;
    }

    /// <summary>Returns the IE in the presentation format of its UF (or <c>ISENTO</c>).</summary>
    /// <returns>For example <c>110.042.490.114</c> (SP) or <c>062.307.904/0081</c> (MG).</returns>
    public override string ToString() => ToString(null, CultureInfo.InvariantCulture);

    /// <summary>Formats the IE.</summary>
    /// <param name="format">
    /// "G" (or an empty/<see langword="null"/> format) for the presentation format of the UF, or
    /// "N" for the digits only (SP rural numbers keep their <c>P</c> prefix). Matching is
    /// case-insensitive. <c>ISENTO</c> formats as <c>ISENTO</c> in both formats.
    /// </param>
    /// <returns>The formatted IE.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is neither "G" nor "N".</exception>
    public string ToString(string? format) => ToString(format, CultureInfo.InvariantCulture);

    /// <summary>Formats the IE; see <see cref="ToString(string?)"/>.</summary>
    /// <param name="format">"G"/empty/<see langword="null"/> (presentation format) or "N" (digits only).</param>
    /// <param name="formatProvider">Ignored; formatting is culture-invariant.</param>
    /// <returns>The formatted IE.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is neither "G" nor "N".</exception>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        bool digitsOnly = ResolveFormat(format);
        Span<char> buffer = stackalloc char[24];
        int written = Write(buffer, digitsOnly);
        return new string(buffer[..written]);
    }

    /// <summary>Writes the IE into a character span.</summary>
    /// <param name="destination">The destination buffer.</param>
    /// <param name="charsWritten">The number of characters written; <c>0</c> when the method returns <see langword="false"/>.</param>
    /// <param name="format">"G"/empty (presentation format) or "N" (digits only).</param>
    /// <param name="provider">Ignored; formatting is culture-invariant.</param>
    /// <returns><see langword="false"/> when <paramref name="destination"/> is too small for the output.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is neither "G" nor "N".</exception>
    /// <remarks>This method performs no allocations.</remarks>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        bool digitsOnly = ResolveFormat(format);
        Span<char> buffer = stackalloc char[24];
        int written = Write(buffer, digitsOnly);
        if (destination.Length < written)
        {
            charsWritten = 0;
            return false;
        }
        buffer[..written].CopyTo(destination);
        charsWritten = written;
        return true;
    }

    private static bool IsIsentoText(ReadOnlySpan<char> value) =>
        value.Trim().Equals(IsentoText, StringComparison.OrdinalIgnoreCase);

    // Normalizes the input into `digits` (the 'P' of SP rural numbers is not stored) and applies
    // the UF rule. `length` is the number of digits written.
    private static bool TryValidate(ReadOnlySpan<char> value, Uf uf, Span<char> digits, out int length, out bool rural)
    {
        length = 0;
        rural = false;
        int start = 0;
        if (uf == Uf.SP)
        {
            // The rural producer prefix must be the first significant character.
            while (start < value.Length && DocumentText.IsIgnored(value[start]))
            {
                start++;
            }
            if (start < value.Length && value[start] is 'P' or 'p')
            {
                rural = true;
                start++;
            }
        }
        if (!DocumentText.TryNormalizeDigits(value[start..], digits, out length) || length == 0)
        {
            return false;
        }
        ReadOnlySpan<char> d = digits[..length];
        if (IsAllSame(d))
        {
            return false;
        }
        return rural ? length == 12 && IsValidSpRural(d) : IsValidDigits(d, uf);
    }

    private static bool IsValidDigits(ReadOnlySpan<char> d, Uf uf) => uf switch
    {
        Uf.AC => d.Length == 13 && d.StartsWith("01") && TwoMod11(d, s_acDf1, s_acDf2),
        Uf.AL => d.Length == 9 && d.StartsWith("24") && TimesTenMod11(d[..8], s_w8) == Digit(d, 8),
        Uf.AM => d.Length == 9 && IsValidAm(d),
        Uf.AP => d.Length == 9 && d.StartsWith("03") && IsValidAp(d),
        Uf.BA => d.Length is 8 or 9 && IsValidBa(d),
        Uf.CE or Uf.ES or Uf.PB or Uf.PI or Uf.SC or Uf.SE => d.Length == 9 && OneMod11(d, s_w8),
        Uf.DF => d.Length == 13 && TwoMod11(d, s_acDf1, s_acDf2),
        Uf.GO => d.Length == 9 && IsValidGo(d),
        Uf.MA => d.Length == 9 && d.StartsWith("12") && OneMod11(d, s_w8),
        Uf.MG => d.Length == 13 && IsValidMg(d),
        Uf.MS => d.Length == 9 && (d.StartsWith("28") || d.StartsWith("50")) && OneMod11(d, s_w8),
        Uf.MT => d.Length == 11 && OneMod11(d, s_mt),
        Uf.PA => d.Length == 9 && IsPaPrefix(d) && OneMod11(d, s_w8),
        Uf.PE => d.Length switch
        {
            9 => TwoMod11(d, s_pe1, s_w8),
            14 => MinusTen(d[..13], s_peCacepe) == Digit(d, 13),
            _ => false,
        },
        Uf.PR => d.Length == 10 && TwoMod11(d, s_pr1, s_pr2),
        Uf.RJ => d.Length == 8 && OneMod11(d, s_rj),
        Uf.RN => d.StartsWith("20") && d.Length switch
        {
            9 => TimesTenMod11(d[..8], s_w8) == Digit(d, 8),
            10 => TimesTenMod11(d[..9], s_w9) == Digit(d, 9),
            _ => false,
        },
        Uf.RO => d.Length switch
        {
            // Before 01/08/2000: 3-digit municipality code + 5-digit company + DV; the DV covers
            // only the company digits.
            9 => MinusTen(d[3..8], s_roOld) == Digit(d, 8),
            14 => MinusTen(d[..13], s_roNew) == Digit(d, 13),
            _ => false,
        },
        Uf.RR => d.Length == 9 && d.StartsWith("24") && CheckDigit.WeightedSum(d[..8], s_rr) % 9 == Digit(d, 8),
        Uf.RS => d.Length == 10 && OneMod11(d, s_rs),
        Uf.SP => d.Length == 12
            && CheckDigit.WeightedSum(d[..8], s_sp1) % 11 % 10 == Digit(d, 8)
            && CheckDigit.WeightedSum(d[..11], s_sp2) % 11 % 10 == Digit(d, 11),
        Uf.TO => d.Length switch
        {
            9 => OneMod11(d, s_w8),
            11 => IsValidTo11(d),
            _ => false,
        },
        _ => false,
    };

    private static int Digit(ReadOnlySpan<char> d, int index) => d[index] - '0';

    // Single DV at the end: standard mod 11 (remainder 0 or 1 → 0, otherwise 11 − remainder).
    private static bool OneMod11(ReadOnlySpan<char> d, int[] weights) =>
        CheckDigit.Mod11CheckDigit(CheckDigit.WeightedSum(d[..^1], weights)) == Digit(d, d.Length - 1);

    // Two DVs at the end: the second is computed over the base plus the first DV.
    private static bool TwoMod11(ReadOnlySpan<char> d, int[] weights1, int[] weights2)
    {
        int n = d.Length;
        return CheckDigit.Mod11CheckDigit(CheckDigit.WeightedSum(d[..(n - 2)], weights1)) == Digit(d, n - 2)
            && CheckDigit.Mod11CheckDigit(CheckDigit.WeightedSum(d[..(n - 1)], weights2)) == Digit(d, n - 1);
    }

    // AL and RN: DV = (sum × 10) mod 11, a remainder of 10 giving 0.
    private static int TimesTenMod11(ReadOnlySpan<char> d, int[] weights)
    {
        int remainder = CheckDigit.WeightedSum(d, weights) * 10 % 11;
        return remainder == 10 ? 0 : remainder;
    }

    // RO and the legacy PE CACEPE: DV = 11 − (sum mod 11), subtracting 10 when the result is 10 or 11.
    private static int MinusTen(ReadOnlySpan<char> d, int[] weights)
    {
        int dv = 11 - CheckDigit.WeightedSum(d, weights) % 11;
        return dv >= 10 ? dv - 10 : dv;
    }

    private static bool IsValidAm(ReadOnlySpan<char> d)
    {
        // SEFAZ-AM: when the sum is below 11 the DV is 11 − sum, otherwise the usual mod 11. A sum of
        // 0 or 1 would need a two-digit DV, so no single digit matches.
        int sum = CheckDigit.WeightedSum(d[..8], s_w8);
        int dv = sum < 11 ? 11 - sum : CheckDigit.Mod11CheckDigit(sum);
        return dv == Digit(d, 8);
    }

    private static bool IsValidAp(ReadOnlySpan<char> d)
    {
        int number = ParseInt(d[..8]);
        (int p, int dd) = number switch
        {
            >= 3000001 and <= 3017000 => (5, 0),
            >= 3017001 and <= 3019022 => (9, 1),
            _ => (0, 0),
        };
        int dv = 11 - (p + CheckDigit.WeightedSum(d[..8], s_w8)) % 11;
        dv = dv switch
        {
            10 => 0,
            11 => dd,
            _ => dv,
        };
        return dv == Digit(d, 8);
    }

    private static bool IsValidBa(ReadOnlySpan<char> d)
    {
        int n = d.Length;
        // 8 digits: the first digit chooses the modulus; 9 digits: the second digit does.
        char selector = n == 8 ? d[0] : d[1];
        int modulus = selector is '6' or '7' or '9' ? 11 : 10;
        int[] weights = n == 8 ? s_ba8 : s_ba9;
        ReadOnlySpan<char> baseDigits = d[..(n - 2)];
        // The second DV (last digit) is computed first, over the base with weights starting one lower.
        int second = BaDigit(CheckDigit.WeightedSum(baseDigits, weights.AsSpan(1)), modulus);
        if (second != Digit(d, n - 1))
        {
            return false;
        }
        // The first DV covers the base followed by the second DV.
        int sum = CheckDigit.WeightedSum(baseDigits, weights) + second * 2;
        return BaDigit(sum, modulus) == Digit(d, n - 2);
    }

    private static int BaDigit(int sum, int modulus)
    {
        int remainder = sum % modulus;
        if (modulus == 10)
        {
            return remainder == 0 ? 0 : 10 - remainder;
        }
        return remainder < 2 ? 0 : 11 - remainder;
    }

    private static bool IsValidGo(ReadOnlySpan<char> d)
    {
        int prefix = Digit(d, 0) * 10 + Digit(d, 1);
        // SEFAZ-GO roteiro: 10, 11 or 15; SINTEGRA roteiro: 10, 11 or 20–29. Both are accepted.
        if (prefix is not (10 or 11 or 15) and not (>= 20 and <= 29))
        {
            return false;
        }
        int number = ParseInt(d[..8]);
        int actual = Digit(d, 8);
        if (number == 11094402)
        {
            // SEFAZ-GO: for this inscription the DV may be 0 or 1.
            return actual is 0 or 1;
        }
        int remainder = CheckDigit.WeightedSum(d[..8], s_w8) % 11;
        int dv = remainder switch
        {
            0 => 0,
            1 => number is >= 10103105 and <= 10119997 ? 1 : 0,
            _ => 11 - remainder,
        };
        return dv == actual;
    }

    private static bool IsValidMg(ReadOnlySpan<char> d)
    {
        // D1: insert a 0 after the 3-digit municipality code, multiply alternately by 1 and 2 from
        // the left and add the digits (not the products) of the results; D1 is the distance to the
        // next multiple of ten.
        int digitSum = 0;
        for (int i = 0; i < 12; i++)
        {
            int digit = i < 3 ? Digit(d, i) : i == 3 ? 0 : Digit(d, i - 1);
            int product = digit * (i % 2 == 0 ? 1 : 2);
            digitSum += product / 10 + product % 10;
        }
        int first = (10 - digitSum % 10) % 10;
        if (first != Digit(d, 11))
        {
            return false;
        }
        // D2: mod 11 over the original 11 digits plus D1, weights 3, 2, 11..2.
        return CheckDigit.Mod11CheckDigit(CheckDigit.WeightedSum(d[..12], s_mg2)) == Digit(d, 12);
    }

    private static bool IsPaPrefix(ReadOnlySpan<char> d) =>
        d[0] == '1' ? d[1] == '5' : d[0] == '7' && d[1] is >= '5' and <= '9';

    private static bool IsValidSpRural(ReadOnlySpan<char> d) =>
        // P0MMMSSSSD000: the DV (10th character counting the P) covers the 8 digits before it.
        CheckDigit.WeightedSum(d[..8], s_sp1) % 11 % 10 == Digit(d, 8);

    private static bool IsValidTo11(ReadOnlySpan<char> d)
    {
        // The 3rd and 4th digits identify the taxpayer type and are excluded from the DV.
        bool type = (d[2], d[3]) is ('0', '1' or '2' or '3') or ('9', '9');
        if (!type)
        {
            return false;
        }
        int sum = Digit(d, 0) * 9 + Digit(d, 1) * 8;
        for (int i = 4; i < 10; i++)
        {
            sum += Digit(d, i) * (11 - i);
        }
        return CheckDigit.Mod11CheckDigit(sum) == Digit(d, 10);
    }

    private static int ParseInt(ReadOnlySpan<char> d)
    {
        int value = 0;
        foreach (char c in d)
        {
            value = value * 10 + (c - '0');
        }
        return value;
    }

    private static bool IsAllSame(ReadOnlySpan<char> chars)
    {
        char first = chars[0];
        foreach (char c in chars)
        {
            if (c != first)
            {
                return false;
            }
        }
        return true;
    }

    private static long PackDigits(ReadOnlySpan<char> digits)
    {
        long packed = 0;
        foreach (char c in digits)
        {
            packed = packed * 10 + (c - '0');
        }
        return packed;
    }

    private static bool ResolveFormat(ReadOnlySpan<char> format)
    {
        if (format.Length == 0)
        {
            return false;
        }
        if (format.Length == 1)
        {
            switch (format[0])
            {
                case 'G' or 'g':
                    return false;
                case 'N' or 'n':
                    return true;
            }
        }
        throw new FormatException($"Format '{DocumentText.Preview(format)}' is not valid for an Inscrição Estadual; use \"G\" (presentation format) or \"N\" (digits only).");
    }

    // Presentation masks from the SINTEGRA roteiros; '#' is a digit placeholder. Null means the
    // roteiro shows the number without punctuation.
    private string? Mask => (_uf, _length) switch
    {
        (Uf.AC, 13) => "##.###.###/###-##",
        (Uf.AM, 9) => "##.###.###-#",
        (Uf.BA, 8) => "######-##",
        (Uf.BA, 9) => "#######-##",
        (Uf.CE, 9) or (Uf.PB, 9) or (Uf.PA, 9) or (Uf.RR, 9) or (Uf.SE, 9) => "########-#",
        (Uf.DF, 13) => "###########-##",
        (Uf.GO, 9) or (Uf.RN, 9) => "##.###.###-#",
        (Uf.MG, 13) => "###.###.###/####",
        (Uf.MT, 11) => "##########-#",
        (Uf.PE, 9) => "#######-##",
        (Uf.PE, 14) => "##.#.###.#######-#",
        (Uf.PR, 10) => "###.#####-##",
        (Uf.RJ, 8) => "##.###.##-#",
        (Uf.RN, 10) => "##.#.###.###-#",
        (Uf.RO, 9) => "###.#####-#",
        (Uf.RO, 14) => "#############-#",
        (Uf.RS, 10) => "###/#######",
        (Uf.SC, 9) => "###.###.###",
        (Uf.SP, 12) when (_flags & RuralFlag) == 0 => "###.###.###.###",
        (Uf.SP, 12) => "P-########.#/###",
        _ => null,
    };

    private int Write(Span<char> destination, bool digitsOnly)
    {
        if (IsIsento)
        {
            IsentoText.AsSpan().CopyTo(destination);
            return IsentoText.Length;
        }
        int length = _length;
        Span<char> digits = stackalloc char[MaxDigits];
        long value = _digits;
        for (int i = length - 1; i >= 0; i--)
        {
            digits[i] = (char)('0' + value % 10);
            value /= 10;
        }
        bool rural = (_flags & RuralFlag) != 0;
        string? mask = digitsOnly ? null : Mask;
        if (mask is null)
        {
            int offset = 0;
            if (rural)
            {
                destination[0] = 'P';
                offset = 1;
            }
            digits[..length].CopyTo(destination[offset..]);
            return offset + length;
        }
        int next = 0;
        for (int i = 0; i < mask.Length; i++)
        {
            destination[i] = mask[i] == '#' ? digits[next++] : mask[i];
        }
        return mask.Length;
    }
}
