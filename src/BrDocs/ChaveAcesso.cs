using System.Globalization;

namespace BrDocs;

/// <summary>
/// Chave de acesso — the 44-character access key that identifies a DF-e (Documento Fiscal
/// Eletrônico): NF-e (model 55), NFC-e (65), CT-e (57), CT-e OS (67) and MDF-e (58).
/// </summary>
/// <remarks>
/// <para>
/// Layout (NF-e Manual de Orientação do Contribuinte — MOC 7.00, item 2.2.6.1, Tabela 2-1; the
/// same 44 positions are used by CT-e, CT-e OS and MDF-e):
/// <c>cUF(2) AAMM(4) CNPJ/CPF(14) mod(2) serie(3) nNF(9) tpEmis(1) cNF(8) cDV(1)</c>.
/// </para>
/// <para>
/// Check digit (MOC 7.00, item 2.2.6.2): mod 11 over the first 43 characters with the weights
/// 2, 3, 4, 5, 6, 7, 8, 9, 2, 3, … applied from right to left; when the remainder is 0 or 1 the DV
/// is 0, otherwise it is <c>11 − remainder</c>. Each character contributes <c>(int)c − 48</c>
/// (Nota Técnica Conjunta 2025.001 v1.00, item 5 "Cálculo do DV da Chave de Acesso"), so digits
/// keep their value and the letters of an alphanumeric CNPJ count as 'A' = 17 … 'Z' = 42.
/// </para>
/// <para>
/// From July 2026 the issuer CNPJ may be alphanumeric (IN RFB nº 2.229/2024). The NT Conjunta
/// 2025.001 restricts letters to the 12 base positions of the CNPJ, i.e. positions 7–18 of the key:
/// <c>[0-9]{6}[A-Z0-9]{12}[0-9]{26}</c>. Lowercase input is normalized to uppercase.
/// </para>
/// <para>
/// A key is valid when, besides the DV, its cUF is one of the 27 IBGE UF codes (see
/// <see cref="BrDocs.Uf"/>), its month is 01–12, its model is one of the five
/// <see cref="ModeloDfe"/> values, and its 14 issuer positions hold either a valid CNPJ (numeric or
/// alphanumeric) or a valid CPF left-padded with <c>000</c> — the NT Conjunta 2025.001 (item 5,
/// "Regras de Validação") states that the CNPJ composing the key must be valid, and the MOC 7.00
/// allows a CPF "precedido por zeros, completando 14 posições" for individual issuers. The CPF
/// form is accepted for every model and série: the série ranges that SEFAZ reserves for CPF
/// issuers of NF-e/NFC-e (MOC Tabela 2-4) are not enforced, so this check is more lenient than
/// validators that tie the issuer type to the série or the model. The
/// emission type (<c>tpEmis</c>) and the random code (<c>cNF</c>) are not range-checked: the MOC
/// worked example itself predates <c>tpEmis</c> and carries a <c>0</c> in that position.
/// </para>
/// <para>
/// What the DV does <em>not</em> catch: when the weighted sum leaves remainder 0 or 1 (both give
/// DV 0), a single-digit substitution that moves the remainder between 0 and 1 keeps the key
/// valid; and a digit ↔ letter substitution in the CNPJ positions whose values differ by a
/// multiple of 11 (e.g. '6' ↔ 'A', 17 − 6 = 11) changes neither the key DV nor the CNPJ DVs.
/// For keys whose DV is not 0, every single digit-for-digit substitution is detected, because
/// <c>weight × delta</c> is never a multiple of 11 for weights 2–9 and deltas 1–9.
/// </para>
/// <para>
/// Input may be formatted or not: dots, dashes, slashes and spaces are ignored (so the DANFE
/// presentation in 11 groups of 4 is accepted); any other character makes the value invalid.
/// All formatting is culture-invariant.
/// </para>
/// <para>
/// The default value <see langword="default"/>/<see langword="new ChaveAcesso()"/> represents 44
/// zeros, which is never a valid key (cUF 00 does not exist).
/// </para>
/// </remarks>
[System.ComponentModel.TypeConverter(typeof(DocumentTypeConverter<ChaveAcesso>))]
public readonly record struct ChaveAcesso : IEquatable<ChaveAcesso>, ISpanFormattable, ISpanParsable<ChaveAcesso>
{
    private const int TotalLength = 44;
    private const int BaseLength = 43;
    private const int FormattedLength = 54; // 11 groups of 4 + 10 separating spaces.
    private const int IssuerStart = 6;
    private const int IssuerLength = 14;
    private const int AlphanumericEnd = 18; // positions 6..17 may hold letters (CNPJ base).

    // mod-11 weights left to right over the 43 base characters: the 2..9 cycle read from the right.
    private static readonly int[] s_weights = CreateWeights();

    private static readonly int[] s_ibgeCodes =
    {
        11, 12, 13, 14, 15, 16, 17, 21, 22, 23, 24, 25, 26, 27, 28, 29, 31, 32, 33, 35, 41, 42, 43, 50, 51, 52, 53,
    };

    private static readonly ModeloDfe[] s_modelos =
    {
        ModeloDfe.Nfe, ModeloDfe.Cte, ModeloDfe.Mdfe, ModeloDfe.Nfce, ModeloDfe.CteOs,
    };

    // Positions 6..17 (CNPJ base, possibly alphanumeric) as a base-36 number: 36^12 < 2^63.
    private readonly ulong _alnum;

    // The 32 numeric positions as two 16-digit decimal numbers: positions 0..5 and 18..27 in
    // _digitsHigh, positions 28..43 in _digitsLow.
    private readonly ulong _digitsHigh;
    private readonly ulong _digitsLow;

    private ChaveAcesso(ulong alnum, ulong digitsHigh, ulong digitsLow)
    {
        _alnum = alnum;
        _digitsHigh = digitsHigh;
        _digitsLow = digitsLow;
    }

    /// <summary>Determines whether the given text is a valid DF-e access key.</summary>
    /// <param name="value">
    /// Formatted or unformatted key text; dots, dashes, slashes and spaces are ignored and
    /// lowercase letters are normalized to uppercase.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the text has 44 significant characters in the official layout,
    /// a known UF, month and model, a valid issuer CNPJ or CPF and a matching check digit.
    /// </returns>
    /// <remarks>This method performs no allocations.</remarks>
    public static bool IsValid(ReadOnlySpan<char> value)
    {
        Span<char> chars = stackalloc char[TotalLength];
        return TryValidate(value, chars);
    }

    /// <summary>Attempts to parse a DF-e access key, formatted or not.</summary>
    /// <param name="value">The text to parse; dots, dashes, slashes and spaces are ignored.</param>
    /// <param name="result">The parsed key when valid; <see langword="default"/> otherwise.</param>
    /// <returns><see langword="true"/> when the text is a valid access key.</returns>
    /// <remarks>This method performs no allocations.</remarks>
    public static bool TryParse(ReadOnlySpan<char> value, out ChaveAcesso result)
    {
        Span<char> chars = stackalloc char[TotalLength];
        if (!TryValidate(value, chars))
        {
            result = default;
            return false;
        }
        result = Pack(chars);
        return true;
    }

    /// <summary>Parses a DF-e access key, throwing when the text is not valid.</summary>
    /// <param name="value">The text to parse; dots, dashes, slashes and spaces are ignored.</param>
    /// <returns>The parsed key.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">The text is not a valid access key.</exception>
    public static ChaveAcesso Parse(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return ParseCore(value.AsSpan());
    }

    /// <summary>Parses a DF-e access key from a character span, throwing when the text is not valid.</summary>
    /// <param name="s">The text to parse; dots, dashes, slashes and spaces are ignored.</param>
    /// <param name="provider">Ignored; parsing is culture-invariant.</param>
    /// <returns>The parsed key.</returns>
    /// <exception cref="FormatException">The text is not a valid access key.</exception>
    public static ChaveAcesso Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => ParseCore(s);

    /// <inheritdoc cref="Parse(string)"/>
    static ChaveAcesso IParsable<ChaveAcesso>.Parse(string s, IFormatProvider? provider) => Parse(s);

    /// <summary>
    /// Attempts to parse an access key from a string. Returns <see langword="false"/> for a
    /// <see langword="null"/> input; see <see cref="TryParse(ReadOnlySpan{char}, out ChaveAcesso)"/>.
    /// </summary>
    static bool IParsable<ChaveAcesso>.TryParse(string? s, IFormatProvider? provider, out ChaveAcesso result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s.AsSpan(), out result);
    }

    /// <summary>Attempts to parse an access key from a character span; see <see cref="TryParse(ReadOnlySpan{char}, out ChaveAcesso)"/>.</summary>
    /// <param name="s">The text to parse; dots, dashes, slashes and spaces are ignored.</param>
    /// <param name="provider">Ignored; parsing is culture-invariant.</param>
    /// <param name="result">The parsed key when valid; <see langword="default"/> otherwise.</param>
    /// <returns><see langword="true"/> when the text is a valid access key.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out ChaveAcesso result) => TryParse(s, out result);

    /// <summary>Returns the key in the DANFE presentation: 11 groups of 4 characters separated by spaces.</summary>
    /// <returns>The formatted key, e.g. "5206 0433 0099 1100 2506 5501 2000 0007 8002 6730 1615".</returns>
    public override string ToString() => string.Create(FormattedLength, this, static (buffer, state) => state.Write(buffer, formatted: true));

    /// <summary>Formats the access key.</summary>
    /// <param name="format">
    /// "G" (or an empty/<see langword="null"/> format) produces 11 space-separated groups of 4;
    /// "N" produces the 44 characters only. Matching is case-insensitive.
    /// </param>
    /// <returns>The formatted key.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is neither "G" nor "N".</exception>
    public string ToString(string? format) => ToString(format, CultureInfo.InvariantCulture);

    /// <summary>Formats the access key; see <see cref="ToString(string?)"/>.</summary>
    /// <param name="format">"G"/empty/<see langword="null"/> grouped, "N" characters only.</param>
    /// <param name="formatProvider">Ignored; formatting is culture-invariant.</param>
    /// <returns>The formatted key.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is neither "G" nor "N".</exception>
    public string ToString(string? format, IFormatProvider? formatProvider) => ResolveFormat(format)
        ? ToString()
        : string.Create(TotalLength, this, static (buffer, state) => state.Write(buffer, formatted: false));

    /// <summary>Writes the access key into a character span.</summary>
    /// <param name="destination">The destination buffer.</param>
    /// <param name="charsWritten">
    /// The number of characters written; <c>0</c> when the method returns <see langword="false"/>.
    /// </param>
    /// <param name="format">"G"/empty for 11 groups of 4; "N" for the 44 characters only.</param>
    /// <param name="provider">Ignored; formatting is culture-invariant.</param>
    /// <returns>
    /// <see langword="false"/> when <paramref name="destination"/> is too small for the output.
    /// </returns>
    /// <exception cref="FormatException"><paramref name="format"/> is neither "G" nor "N".</exception>
    /// <remarks>This method performs no allocations.</remarks>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        bool formatted = ResolveFormat(format);
        int requiredLength = formatted ? FormattedLength : TotalLength;
        if (destination.Length < requiredLength)
        {
            charsWritten = 0;
            return false;
        }
        charsWritten = Write(destination, formatted);
        return true;
    }

    /// <summary>The issuer's federative unit (cUF, positions 1–2), e.g. <see cref="Uf.GO"/> for code 52.</summary>
    public Uf Uf => (Uf)ReadNumber(0, 2);

    /// <summary>
    /// The emission year and month (AAMM, positions 3–6) as the first day of that month; the
    /// two-digit year is read as 20AA (e.g. "0604" is April 2006).
    /// </summary>
    public DateOnly Emissao
    {
        get
        {
            // The default value has month 00; keep the getter total instead of throwing.
            int month = ReadNumber(4, 2);
            return new DateOnly(2000 + ReadNumber(2, 2), month == 0 ? 1 : month, 1);
        }
    }

    /// <summary>
    /// The 14 raw issuer positions (7–20): a CNPJ (numeric or alphanumeric) or, for individual
    /// issuers, a CPF left-padded with <c>000</c>. Use <see cref="TryGetCnpj"/> and
    /// <see cref="TryGetCpf"/> to interpret it.
    /// </summary>
    public string IssuerDocument
    {
        get
        {
            Span<char> chars = stackalloc char[TotalLength];
            Decode(chars);
            return new string(chars.Slice(IssuerStart, IssuerLength));
        }
    }

    /// <summary>
    /// Returns <see langword="true"/> when the issuer CNPJ uses the alphanumeric format (a letter
    /// in positions 7–18). Such keys cannot be printed as a CODE-128C barcode (NT Conjunta 2025.001, item 6).
    /// </summary>
    public bool IsAlphanumeric
    {
        get
        {
            Span<char> chars = stackalloc char[TotalLength];
            Decode(chars);
            foreach (char c in chars[IssuerStart..AlphanumericEnd])
            {
                if (c >= 'A')
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>The document model (mod, positions 21–22).</summary>
    public ModeloDfe Modelo => (ModeloDfe)ReadNumber(20, 2);

    /// <summary>The series (serie, positions 23–25), 0–999.</summary>
    public int Serie => ReadNumber(22, 3);

    /// <summary>The document number (nNF/nCT/nMDF, positions 26–34), 0–999 999 999.</summary>
    public int Numero => ReadNumber(25, 9);

    /// <summary>The emission type (tpEmis, position 35): 1 for normal emission, other values for contingencies.</summary>
    public int TipoEmissao => ReadNumber(34, 1);

    /// <summary>The 8-digit random code (cNF/cCT/cMDF, positions 36–43) as a number; leading zeros are not significant.</summary>
    public int CodigoNumerico => ReadNumber(35, 8);

    /// <summary>The check digit (cDV, position 44).</summary>
    public int CheckDigit => ReadNumber(43, 1);

    /// <summary>
    /// Interprets the issuer positions as a CNPJ (numeric or alphanumeric).
    /// </summary>
    /// <param name="cnpj">The issuer CNPJ when the 14 positions form a valid CNPJ; <see langword="default"/> otherwise.</param>
    /// <returns><see langword="true"/> when the 14 issuer positions are a valid CNPJ.</returns>
    /// <remarks>
    /// For NF-e/NFC-e the series tells the two cases apart (MOC 7.00, Tabela 2-4: series 910–969
    /// are reserved for CPF issuers); a value such as <c>000</c> + a CPF can, rarely, also satisfy
    /// the CNPJ check digits, in which case both this method and <see cref="TryGetCpf"/> succeed.
    /// </remarks>
    public bool TryGetCnpj(out Cnpj cnpj)
    {
        Span<char> chars = stackalloc char[TotalLength];
        Decode(chars);
        return Cnpj.TryParse(chars.Slice(IssuerStart, IssuerLength), out cnpj);
    }

    /// <summary>
    /// Interprets the issuer positions as a CPF left-padded with <c>000</c> (individual issuers,
    /// NT 2018.001 / MOC 7.00 item 2.2.6.1).
    /// </summary>
    /// <param name="cpf">The issuer CPF when the positions hold <c>000</c> + a valid CPF; <see langword="default"/> otherwise.</param>
    /// <returns><see langword="true"/> when the issuer positions are <c>000</c> followed by a valid CPF.</returns>
    /// <remarks>See <see cref="TryGetCnpj"/> for the rare case in which both interpretations succeed.</remarks>
    public bool TryGetCpf(out Cpf cpf)
    {
        Span<char> chars = stackalloc char[TotalLength];
        Decode(chars);
        return TryGetPaddedCpf(chars.Slice(IssuerStart, IssuerLength), out cpf);
    }

    /// <summary>Generates a random valid access key with a numeric issuer CNPJ, useful for tests and fake data.</summary>
    /// <param name="rng">Optional source of randomness; defaults to <see cref="Random.Shared"/>.</param>
    /// <returns>
    /// A key with a random UF, a month between 2010 and 2035, a random model, series 000–889, a
    /// random number and code, <c>tpEmis</c> 1, a generated numeric CNPJ and a matching DV.
    /// </returns>
    public static ChaveAcesso Generate(Random? rng = null)
    {
        Random random = rng ?? Random.Shared;
        Span<char> chars = stackalloc char[TotalLength];
        WriteNumber(chars, 0, 2, s_ibgeCodes[random.Next(s_ibgeCodes.Length)]);
        WriteNumber(chars, 2, 2, random.Next(10, 36));
        WriteNumber(chars, 4, 2, random.Next(1, 13));
        Cnpj.Generate(random).TryFormat(chars.Slice(IssuerStart, IssuerLength), out _, "N", CultureInfo.InvariantCulture);
        WriteNumber(chars, 20, 2, (int)s_modelos[random.Next(s_modelos.Length)]);
        WriteNumber(chars, 22, 3, random.Next(0, 890));
        WriteNumber(chars, 25, 9, random.Next(1, 1_000_000_000));
        chars[34] = '1';
        WriteNumber(chars, 35, 8, random.Next(0, 100_000_000));
        chars[43] = (char)('0' + ComputeCheckDigit(chars[..BaseLength]));
        return Pack(chars);
    }

    private static bool TryValidate(ReadOnlySpan<char> value, Span<char> chars)
    {
        if (!DocumentText.TryNormalizeUpperAlphanumeric(value, chars, out int written) || written != TotalLength)
        {
            return false;
        }
        // NT Conjunta 2025.001: letters only in the 12 CNPJ base positions (6..17, zero-based).
        for (int i = 0; i < TotalLength; i++)
        {
            if ((i < IssuerStart || i >= AlphanumericEnd) && !char.IsAsciiDigit(chars[i]))
            {
                return false;
            }
        }
        if (!UfExtensions.TryFromIbgeCode(ToNumber(chars.Slice(0, 2)), out _))
        {
            return false;
        }
        int month = ToNumber(chars.Slice(4, 2));
        if (month is < 1 or > 12)
        {
            return false;
        }
        if (!IsKnownModelo(ToNumber(chars.Slice(20, 2))))
        {
            return false;
        }
        ReadOnlySpan<char> issuer = chars.Slice(IssuerStart, IssuerLength);
        if (!Cnpj.IsValid(issuer) && !TryGetPaddedCpf(issuer, out _))
        {
            return false;
        }
        return ComputeCheckDigit(chars[..BaseLength]) == chars[BaseLength] - '0';
    }

    private static ChaveAcesso ParseCore(ReadOnlySpan<char> value)
    {
        Span<char> chars = stackalloc char[TotalLength];
        if (!TryValidate(value, chars))
        {
            throw new FormatException($"'{DocumentText.Preview(value)}' is not a valid DF-e access key (chave de acesso).");
        }
        return Pack(chars);
    }

    private static bool ResolveFormat(ReadOnlySpan<char> format) => format.Length switch
    {
        0 => true,
        1 when format[0] is 'G' or 'g' => true,
        1 when format[0] is 'N' or 'n' => false,
        _ => throw new FormatException($"Format '{DocumentText.Preview(format)}' is not valid for an access key; use \"G\" (11 groups of 4) or \"N\" (44 characters)."),
    };

    private static int ComputeCheckDigit(ReadOnlySpan<char> baseChars) =>
        BrDocs.CheckDigit.Mod11CheckDigit(BrDocs.CheckDigit.WeightedSum(baseChars, s_weights));

    private static int[] CreateWeights()
    {
        int[] weights = new int[BaseLength];
        for (int i = 0; i < BaseLength; i++)
        {
            weights[i] = 2 + ((BaseLength - 1 - i) % 8);
        }
        return weights;
    }

    private static bool IsKnownModelo(int code)
    {
        foreach (ModeloDfe modelo in s_modelos)
        {
            if ((int)modelo == code)
            {
                return true;
            }
        }
        return false;
    }

    private static bool TryGetPaddedCpf(ReadOnlySpan<char> issuer, out Cpf cpf)
    {
        if (issuer[0] != '0' || issuer[1] != '0' || issuer[2] != '0')
        {
            cpf = default;
            return false;
        }
        return Cpf.TryParse(issuer[3..], out cpf);
    }

    private static int ToNumber(ReadOnlySpan<char> digits)
    {
        int value = 0;
        foreach (char c in digits)
        {
            value = value * 10 + (c - '0');
        }
        return value;
    }

    private static void WriteNumber(Span<char> chars, int start, int length, int value)
    {
        for (int i = start + length - 1; i >= start; i--)
        {
            chars[i] = (char)('0' + value % 10);
            value /= 10;
        }
    }

    private static ChaveAcesso Pack(ReadOnlySpan<char> chars)
    {
        ulong alnum = 0;
        for (int i = IssuerStart; i < AlphanumericEnd; i++)
        {
            char c = chars[i];
            alnum = alnum * 36 + (ulong)(c <= '9' ? c - '0' : c - 'A' + 10);
        }
        ulong high = 0;
        for (int i = 0; i < IssuerStart; i++)
        {
            high = high * 10 + (ulong)(chars[i] - '0');
        }
        for (int i = AlphanumericEnd; i < 28; i++)
        {
            high = high * 10 + (ulong)(chars[i] - '0');
        }
        ulong low = 0;
        for (int i = 28; i < TotalLength; i++)
        {
            low = low * 10 + (ulong)(chars[i] - '0');
        }
        return new ChaveAcesso(alnum, high, low);
    }

    private void Decode(Span<char> chars)
    {
        ulong low = _digitsLow;
        for (int i = TotalLength - 1; i >= 28; i--)
        {
            chars[i] = (char)('0' + (int)(low % 10));
            low /= 10;
        }
        ulong high = _digitsHigh;
        for (int i = 27; i >= AlphanumericEnd; i--)
        {
            chars[i] = (char)('0' + (int)(high % 10));
            high /= 10;
        }
        for (int i = IssuerStart - 1; i >= 0; i--)
        {
            chars[i] = (char)('0' + (int)(high % 10));
            high /= 10;
        }
        ulong alnum = _alnum;
        for (int i = AlphanumericEnd - 1; i >= IssuerStart; i--)
        {
            int index = (int)(alnum % 36);
            chars[i] = index < 10 ? (char)('0' + index) : (char)('A' + index - 10);
            alnum /= 36;
        }
    }

    private int ReadNumber(int start, int length)
    {
        Span<char> chars = stackalloc char[TotalLength];
        Decode(chars);
        return ToNumber(chars.Slice(start, length));
    }

    private int Write(Span<char> destination, bool formatted)
    {
        Span<char> chars = stackalloc char[TotalLength];
        Decode(chars);
        if (!formatted)
        {
            chars.CopyTo(destination);
            return TotalLength;
        }
        int position = 0;
        for (int group = 0; group < 11; group++)
        {
            if (group > 0)
            {
                destination[position++] = ' ';
            }
            chars.Slice(group * 4, 4).CopyTo(destination[position..]);
            position += 4;
        }
        return FormattedLength;
    }
}
