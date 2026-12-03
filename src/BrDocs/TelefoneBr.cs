using System.Globalization;

namespace BrDocs;

/// <summary>
/// Telefone BR — a Brazilian phone number: a geographic number (an ANATEL Código Nacional (DDD)
/// plus an 8-digit fixed-line or 9-digit mobile subscriber number) or a non-geographic one
/// (<c>0800</c>/<c>0300</c>/<c>0500</c>/<c>0900</c> + 7 digits, or the nationwide 8-digit
/// <c>3003</c>/<c>4003</c>/<c>4004</c>/<c>4020</c>/<c>4062</c> numbers); see <see cref="Kind"/>.
/// </summary>
/// <remarks>
/// <para>
/// The number follows ITU-T E.164 with country code <c>+55</c> (Resolução ANATEL
/// nº 749/2022 — Plano de Numeração / Regulamento de Numeração dos Serviços de
/// Telecomunicações): a 2-digit Código Nacional (the DDD, validated against the 67 codes of
/// the ANATEL PGCN, Despacho Decisório nº 20/2026/PRRE/SPR) followed by the subscriber
/// number. A mobile number has 9 digits starting with <c>9</c> (art. 12); a fixed-line
/// number has 8 digits starting with <c>2</c>–<c>6</c> (art. 11 — the STFC/SCM range; from
/// 2027-03-01 Resolução ANATEL nº 777/2025 restricts STFC to 2–5).
/// </para>
/// <para>
/// Accepted input forms, in every combination of the ignored punctuation
/// (dots, dashes, slashes, spaces and the parentheses of the display form):
/// the local form "DDD + subscriber number" (<c>11912345678</c>), the display form
/// (<c>(11) 91234-5678</c>), the same with an explicit country code
/// (<c>+5511912345678</c>, E.164) and the same with a bare "55" country code
/// (<c>5511987654321</c>). The bare "55" is
/// only read as a country code when 12 or 13 digits remain, so the DDD 55 (Rio Grande do Sul)
/// is never confused with it: <c>55987654321</c> is DDD 55 + a mobile number. A leading
/// <c>+</c> is only valid together with the country code; the legacy <c>00</c> dialing
/// prefix is not accepted.
/// </para>
/// <para>
/// The national trunk prefix <c>0</c> (<c>011 91234-5678</c>) and the long-distance form
/// <c>0 + CSP + DDD + number</c> (<c>0 21 11 91234-5678</c>, where the 2-digit carrier
/// selection code (CSP) does not start with 0) are accepted and normalized away. Non-geographic
/// numbers are accepted as dialed (<c>0800 123 4567</c>, <c>4004-0001</c>) or in E.164 without
/// the trunk zero (<c>+558001234567</c>, <c>+5540040001</c>). Foreign numbers are rejected.
/// </para>
/// <para>
/// Formatting: the display form is "(11) 91234-5678" for mobile, "(11) 3123-4567" for
/// fixed lines, "0800 123 4567" and "4004-0001" for non-geographic numbers; "N" produces the
/// national digits only (DDD + subscriber number, or the non-geographic number as dialed); and
/// <see cref="ToE164"/> produces the full international form, e.g. "+5511912345678".
/// All formatting is culture-invariant.
/// </para>
/// <para>
/// The default value <see langword="default"/>/<see langword="new TelefoneBr()"/> represents
/// the all-zero digits "(00) 0000-0000", which is never a valid phone number (DDD 00 does
/// not exist).
/// </para>
/// </remarks>
[System.ComponentModel.TypeConverter(typeof(DocumentTypeConverter<TelefoneBr>))]
public readonly record struct TelefoneBr : IEquatable<TelefoneBr>, ISpanFormattable, ISpanParsable<TelefoneBr>
{
    private const int NationalMaxLength = 11;    // DDD (2) + 9-digit mobile subscriber.
    private const int MaxInputDigits = 14;       // 0 + CSP (2) + DDD (2) + 9-digit subscriber.

    // Geographic: DDD (11..99) + subscriber (8 or 9 digits). Non-geographic: _ddd holds the X of
    // "0X00" (3, 5, 8 or 9) with a 7-digit subscriber, or 0 for the 8-digit nationwide numbers
    // (the whole number in _subscriber).
    private readonly byte _ddd;
    private readonly uint _subscriber;
    private readonly TelefoneBrKind _kind;

    private TelefoneBr(byte ddd, uint subscriber, TelefoneBrKind kind)
    {
        _ddd = ddd;
        _subscriber = subscriber;
        _kind = kind;
    }

    private enum Form
    {
        Display,
        National,
        E164,
    }

    /// <summary>
    /// Determines whether the given text represents a valid Brazilian geographic phone number.
    /// </summary>
    /// <param name="value">
    /// Local ("DDD + number"), E.164 ("+55…") or bare-country-code ("55…") phone text; dots,
    /// dashes, slashes and spaces are ignored and a single leading <c>+</c> is allowed.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the DDD is one of the 67 ANATEL codes, a 9-digit
    /// subscriber number starts with <c>9</c> (mobile) and an 8-digit one starts with
    /// <c>2</c>–<c>6</c> (fixed).
    /// </returns>
    /// <remarks>This method performs no allocations.</remarks>
    public static bool IsValid(ReadOnlySpan<char> value) => TryResolve(value, out _, out _, out _);

    /// <summary>Attempts to parse a phone number, in every accepted input form.</summary>
    /// <param name="value">
    /// Local, E.164 or bare-country-code phone text; dots, dashes, slashes and spaces are
    /// ignored and a single leading <c>+</c> is allowed.
    /// </param>
    /// <param name="result">The parsed phone when valid; <see langword="default"/> otherwise.</param>
    /// <returns><see langword="true"/> when the text is a valid phone number.</returns>
    /// <remarks>This method performs no allocations.</remarks>
    public static bool TryParse(ReadOnlySpan<char> value, out TelefoneBr result)
    {
        if (!TryResolve(value, out byte ddd, out uint subscriber, out TelefoneBrKind kind))
        {
            result = default;
            return false;
        }
        result = new TelefoneBr(ddd, subscriber, kind);
        return true;
    }

    /// <summary>Parses a phone number, throwing when the text is not valid.</summary>
    /// <param name="value">
    /// Local, E.164 or bare-country-code phone text; dots, dashes, slashes and spaces are
    /// ignored and a single leading <c>+</c> is allowed.
    /// </param>
    /// <returns>The parsed phone.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="FormatException">The text is not a valid phone number.</exception>
    public static TelefoneBr Parse(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return ParseCore(value.AsSpan());
    }

    /// <summary>Parses a phone number from a character span, throwing when the text is not valid.</summary>
    /// <param name="s">The text to parse; formatting characters are ignored.</param>
    /// <param name="provider">Ignored; phone parsing is culture-invariant.</param>
    /// <returns>The parsed phone.</returns>
    /// <exception cref="FormatException">The text is not a valid phone number.</exception>
    public static TelefoneBr Parse(ReadOnlySpan<char> s, IFormatProvider? provider) => ParseCore(s);

    /// <inheritdoc cref="Parse(string)"/>
    static TelefoneBr IParsable<TelefoneBr>.Parse(string s, IFormatProvider? provider) => Parse(s);

    /// <summary>
    /// Attempts to parse a phone from a string. Returns <see langword="false"/> for a
    /// <see langword="null"/> input; see <see cref="TryParse(ReadOnlySpan{char}, out TelefoneBr)"/>.
    /// </summary>
    static bool IParsable<TelefoneBr>.TryParse(string? s, IFormatProvider? provider, out TelefoneBr result)
    {
        if (s is null)
        {
            result = default;
            return false;
        }
        return TryParse(s.AsSpan(), out result);
    }

    /// <summary>Attempts to parse a phone from a character span; see <see cref="TryParse(ReadOnlySpan{char}, out TelefoneBr)"/>.</summary>
    /// <param name="s">The text to parse; formatting characters are ignored.</param>
    /// <param name="provider">Ignored; phone parsing is culture-invariant.</param>
    /// <param name="result">The parsed phone when valid; <see langword="default"/> otherwise.</param>
    /// <returns><see langword="true"/> when the text is a valid phone number.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out TelefoneBr result) => TryParse(s, out result);

    /// <summary>
    /// Returns the phone in its display form: "(11) 91234-5678" for mobile, "(11) 3123-4567"
    /// for fixed lines, "0800 123 4567" or "4004-0001" for non-geographic numbers.
    /// </summary>
    /// <returns>The formatted phone, e.g. "(11) 91234-5678".</returns>
    public override string ToString() => Create(Form.Display);

    /// <summary>Formats the phone.</summary>
    /// <param name="format">
    /// "G" (or an empty/<see langword="null"/> format) produces the display form;
    /// "N" produces the national digits only (DDD + subscriber number). Matching is
    /// case-insensitive.
    /// </param>
    /// <returns>The formatted phone.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is neither "G" nor "N".</exception>
    public string ToString(string? format) => ToString(format, CultureInfo.InvariantCulture);

    /// <summary>Formats the phone; see <see cref="ToString(string?)"/>.</summary>
    /// <param name="format">"G"/empty/<see langword="null"/> display form, "N" national digits.</param>
    /// <param name="formatProvider">Ignored; phone formatting is culture-invariant.</param>
    /// <returns>The formatted phone.</returns>
    /// <exception cref="FormatException"><paramref name="format"/> is neither "G" nor "N".</exception>
    public string ToString(string? format, IFormatProvider? formatProvider)
        => Create(ResolveFormat(format) ? Form.Display : Form.National);

    /// <summary>Writes the phone into a character span.</summary>
    /// <param name="destination">The destination buffer.</param>
    /// <param name="charsWritten">
    /// The number of characters written; <c>0</c> when the method returns <see langword="false"/>.
    /// </param>
    /// <param name="format">"G"/empty for the display form; "N" for the national digits only.</param>
    /// <param name="provider">Ignored; phone formatting is culture-invariant.</param>
    /// <returns>
    /// <see langword="false"/> when <paramref name="destination"/> is too small for the output.
    /// </returns>
    /// <exception cref="FormatException"><paramref name="format"/> is neither "G" nor "N".</exception>
    /// <remarks>This method performs no allocations.</remarks>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
    {
        Form form = ResolveFormat(format) ? Form.Display : Form.National;
        if (destination.Length < LengthOf(form))
        {
            charsWritten = 0;
            return false;
        }
        charsWritten = Write(destination, form);
        return true;
    }

    /// <summary>
    /// The Código Nacional (DDD) of the number, e.g. 11 for São Paulo; <c>0</c> for a
    /// non-geographic number.
    /// </summary>
    public int Ddd => _kind == TelefoneBrKind.NonGeographic ? 0 : _ddd;

    /// <summary>Whether the number is a fixed line, a mobile or a non-geographic number.</summary>
    public TelefoneBrKind Kind => _kind;

    /// <summary>Returns <see langword="true"/> when the subscriber number has 9 digits starting with 9 (mobile).</summary>
    public bool IsMobile => _kind == TelefoneBrKind.Mobile;

    /// <summary>Returns <see langword="true"/> when the subscriber number has 8 digits starting with 2–6 (fixed line).</summary>
    public bool IsFixed => _kind == TelefoneBrKind.Fixed;

    /// <summary>
    /// The subscriber number without the DDD — 9 digits for mobile ("91234 5678" as
    /// "912345678") or 8 digits for fixed lines ("31234567"). A non-geographic number has no
    /// DDD, so this is the whole national number ("08001234567", "40040001").
    /// </summary>
    public string Subscriber => _kind == TelefoneBrKind.NonGeographic
        ? Create(Form.National)
        : string.Create(IsMobile ? 9 : 8, this, static (buffer, state) => state.WriteSubscriber(buffer));

    /// <summary>
    /// Returns the number in the international E.164 form: "+55" followed by the DDD and the
    /// subscriber number, e.g. "+5511912345678" — or by the non-geographic number without its
    /// trunk zero, e.g. "+558001234567" and "+5540040001".
    /// </summary>
    /// <returns>The E.164 representation of the number.</returns>
    public string ToE164() => Create(Form.E164);

    /// <summary>
    /// Generates a random valid mobile phone number, useful for tests and fake data.
    /// </summary>
    /// <param name="rng">Optional source of randomness; defaults to <see cref="Random.Shared"/>.</param>
    /// <returns>A phone with a random ANATEL DDD and a 9-digit subscriber number starting with 9.</returns>
    public static TelefoneBr Generate(Random? rng = null)
    {
        Random random = rng ?? Random.Shared;
        byte ddd = (byte)AnatelDddTable.GetRandom(random);
        uint subscriber = 900_000_000u + (uint)random.Next(100_000_000);
        return new TelefoneBr(ddd, subscriber, TelefoneBrKind.Mobile);
    }

    /// <summary>
    /// Generates a random valid fixed-line phone number, useful for tests and fake data.
    /// </summary>
    /// <param name="rng">Optional source of randomness; defaults to <see cref="Random.Shared"/>.</param>
    /// <returns>
    /// A phone with a random ANATEL DDD and an 8-digit subscriber number starting with 2–5,
    /// the range of the fixed lines in actual STFC use.
    /// </returns>
    public static TelefoneBr GenerateFixed(Random? rng = null)
    {
        Random random = rng ?? Random.Shared;
        byte ddd = (byte)AnatelDddTable.GetRandom(random);
        // 8 digits starting with 2–5, the range of the fixed lines in actual STFC use.
        uint subscriber = (uint)(20_000_000 + random.Next(0, 4) * 10_000_000 + random.Next(10_000_000));
        return new TelefoneBr(ddd, subscriber, TelefoneBrKind.Fixed);
    }

    private static bool TryResolve(ReadOnlySpan<char> value, out byte ddd, out uint subscriber, out TelefoneBrKind kind)
    {
        ddd = 0;
        subscriber = 0;
        kind = TelefoneBrKind.Fixed;

        // Collect the digits, allowing a single '+' before the first digit (E.164 marker);
        // parentheses are part of the display form and are ignored like the other punctuation.
        Span<char> buffer = stackalloc char[MaxInputDigits];
        bool plus = false;
        int written = 0;
        foreach (char c in value)
        {
            if (DocumentText.IsIgnored(c) || c is '(' or ')')
            {
                continue;
            }
            if (c == '+')
            {
                if (plus || written != 0)
                {
                    return false;
                }
                plus = true;
                continue;
            }
            if ((uint)(c - '0') > 9u)
            {
                return false;
            }
            if (written >= buffer.Length)
            {
                return false;
            }
            buffer[written++] = c;
        }
        ReadOnlySpan<char> digits = buffer[..written];

        if (plus)
        {
            // A '+' requires the country code: only "+55…" is valid E.164 for Brazil. After it
            // comes a geographic number or a non-geographic one without its trunk zero.
            if (digits.Length < 2 || digits[0] != '5' || digits[1] != '5')
            {
                return false;
            }
            ReadOnlySpan<char> national = digits[2..];
            return TryResolveNonGeographic(national, trunkZero: false, out ddd, out subscriber, out kind)
                || (national.Length is 10 or 11 && TryResolveGeographic(national, out ddd, out subscriber, out kind));
        }

        switch (digits.Length)
        {
            case 8:
                // The nationwide 8-digit numbers (3003, 4003, 4004, 4020, 4062).
                return TryResolveNonGeographic(digits, trunkZero: false, out ddd, out subscriber, out kind);
            case 10 or 11 when digits[0] != '0':
                return TryResolveGeographic(digits, out ddd, out subscriber, out kind);
            case 11 or 12 when digits[0] == '0':
                // "0800 123 4567" (11 digits) or the trunk prefix: 0 + DDD + number. No DDD ends
                // in 0, so "0X00…" is never a trunk-prefixed DDD.
                return TryResolveNonGeographic(digits, trunkZero: true, out ddd, out subscriber, out kind)
                    || TryResolveGeographic(digits[1..], out ddd, out subscriber, out kind);
            case 12 or 13 when digits[0] == '5' && digits[1] == '5':
                // A bare "55" country code; 10 or 11 digits remain (DDD 55 alone is 10 or 11 digits).
                return TryResolveGeographic(digits[2..], out ddd, out subscriber, out kind);
            case 13 or 14 when digits[0] == '0' && digits[1] != '0':
                // Long-distance dialing: 0 + CSP (2 digits, not starting with 0) + DDD + number.
                // Rejecting a CSP starting with 0 keeps the legacy "00" international prefix out.
                return TryResolveGeographic(digits[3..], out ddd, out subscriber, out kind);
            default:
                return false;
        }
    }

    private static bool TryResolveGeographic(ReadOnlySpan<char> national, out byte ddd, out uint subscriber, out TelefoneBrKind kind)
    {
        ddd = 0;
        subscriber = 0;
        kind = TelefoneBrKind.Fixed;
        int code = (national[0] - '0') * 10 + (national[1] - '0');
        if (!AnatelDddTable.Contains(code))
        {
            return false;
        }

        if (national.Length == NationalMaxLength)
        {
            // Mobile: 9 digits starting with 9 (Resolução ANATEL nº 749/2022, art. 12).
            if (national[2] != '9')
            {
                return false;
            }
            kind = TelefoneBrKind.Mobile;
        }
        else if (national[2] is < '2' or > '6')
        {
            // Fixed line: 8 digits starting with 2–6 (art. 11 — the STFC/SCM range).
            return false;
        }
        ddd = (byte)code;
        subscriber = ParseDigits(national[2..]);
        return true;
    }

    /// <summary>
    /// Non-geographic numbers: "0X00" + 7 digits with X ∈ {3, 5, 8, 9} (0300 shared cost, 0500
    /// donations, 0800 free call, 0900 premium rate) and the nationwide 8-digit numbers starting
    /// 3003, 4003, 4004, 4020 or 4062. <paramref name="trunkZero"/> says whether the "0X00" form
    /// still carries its leading zero (as dialed) or not (after "+55").
    /// </summary>
    private static bool TryResolveNonGeographic(ReadOnlySpan<char> number, bool trunkZero, out byte ddd, out uint subscriber, out TelefoneBrKind kind)
    {
        ddd = 0;
        subscriber = 0;
        kind = TelefoneBrKind.Fixed;
        ReadOnlySpan<char> service = trunkZero ? (number.Length == 11 && number[0] == '0' ? number[1..] : default) : number;
        if (service.Length == 10 && service[0] is '3' or '5' or '8' or '9' && service[1] == '0' && service[2] == '0')
        {
            ddd = (byte)(service[0] - '0');
            subscriber = ParseDigits(service[3..]);
            kind = TelefoneBrKind.NonGeographic;
            return true;
        }
        if (!trunkZero && number.Length == 8
            && (number.StartsWith("3003") || number.StartsWith("4003") || number.StartsWith("4004")
                || number.StartsWith("4020") || number.StartsWith("4062")))
        {
            subscriber = ParseDigits(number);
            kind = TelefoneBrKind.NonGeographic;
            return true;
        }
        return false;
    }

    private static uint ParseDigits(ReadOnlySpan<char> digits)
    {
        uint result = 0;
        foreach (char c in digits)
        {
            result = result * 10 + (uint)(c - '0');
        }
        return result;
    }

    private static TelefoneBr ParseCore(ReadOnlySpan<char> value)
    {
        if (!TryResolve(value, out byte ddd, out uint subscriber, out TelefoneBrKind kind))
        {
            throw new FormatException($"'{DocumentText.Preview(value, mask: true)}' is not a valid Brazilian phone number.");
        }
        return new TelefoneBr(ddd, subscriber, kind);
    }

    private static bool ResolveFormat(ReadOnlySpan<char> format) => format.Length switch
    {
        0 => true,
        1 when format[0] is 'G' or 'g' => true,
        1 when format[0] is 'N' or 'n' => false,
        _ => throw new FormatException($"Format '{DocumentText.Preview(format)}' is not valid for a Brazilian phone number; use \"G\" (formatted) or \"N\" (national digits only)."),
    };

    private string Create(Form form)
        => string.Create(LengthOf(form), (this, form), static (buffer, state) => state.Item1.Write(buffer, state.form));

    private int LengthOf(Form form) => (_kind, _ddd != 0, form) switch
    {
        (TelefoneBrKind.Mobile, _, Form.Display) => 15,         // "(11) 91234-5678"
        (TelefoneBrKind.Mobile, _, Form.National) => 11,        // "11912345678"
        (TelefoneBrKind.Mobile, _, _) => 14,                    // "+5511912345678"
        (TelefoneBrKind.NonGeographic, true, Form.Display) => 13, // "0800 123 4567"
        (TelefoneBrKind.NonGeographic, true, Form.National) => 11, // "08001234567"
        (TelefoneBrKind.NonGeographic, true, _) => 13,          // "+558001234567"
        (TelefoneBrKind.NonGeographic, false, Form.Display) => 9, // "4004-0001"
        (TelefoneBrKind.NonGeographic, false, Form.National) => 8, // "40040001"
        (TelefoneBrKind.NonGeographic, false, _) => 11,         // "+5540040001"
        (_, _, Form.Display) => 14,                             // "(11) 3123-4567"
        (_, _, Form.National) => 10,                            // "1131234567"
        _ => 13,                                                // "+551131234567"
    };

    private void WriteSubscriber(Span<char> destination)
    {
        uint value = _subscriber;
        int length = _kind switch
        {
            TelefoneBrKind.Mobile => 9,
            TelefoneBrKind.NonGeographic when _ddd != 0 => 7,
            _ => 8,
        };
        for (int i = length - 1; i >= 0; i--)
        {
            destination[i] = (char)('0' + value % 10);
            value /= 10;
        }
    }

    private int Write(Span<char> destination, Form form)
    {
        if (_kind == TelefoneBrKind.NonGeographic)
        {
            return WriteNonGeographic(destination, form);
        }
        bool mobile = _kind == TelefoneBrKind.Mobile;
        switch (form)
        {
            case Form.National:
                destination[0] = (char)('0' + _ddd / 10);
                destination[1] = (char)('0' + _ddd % 10);
                WriteSubscriber(destination[2..]);
                return mobile ? NationalMaxLength : NationalMaxLength - 1;
            case Form.E164:
                destination[0] = '+';
                destination[1] = '5';
                destination[2] = '5';
                destination[3] = (char)('0' + _ddd / 10);
                destination[4] = (char)('0' + _ddd % 10);
                WriteSubscriber(destination[5..]);
                return mobile ? 14 : 13;
        }
        destination[0] = '(';
        destination[1] = (char)('0' + _ddd / 10);
        destination[2] = (char)('0' + _ddd % 10);
        destination[3] = ')';
        destination[4] = ' ';
        WriteSubscriber(destination[5..]);
        if (mobile)
        {
            // "(11) 91234-5678": the dash goes after the first 5 subscriber digits, so the
            // last 4 digits move one char to the right (copy from the end backwards).
            destination[14] = destination[13];
            destination[13] = destination[12];
            destination[12] = destination[11];
            destination[11] = destination[10];
            destination[10] = '-';
            return 15;
        }
        // "(11) 3123-4567": the dash goes after the first 4 subscriber digits, so the last
        // 4 digits move one char to the right (copy from the end backwards).
        destination[13] = destination[12];
        destination[12] = destination[11];
        destination[11] = destination[10];
        destination[10] = destination[9];
        destination[9] = '-';
        return 14;
    }

    private int WriteNonGeographic(Span<char> destination, Form form)
    {
        int offset = 0;
        if (form == Form.E164)
        {
            destination[0] = '+';
            destination[1] = '5';
            destination[2] = '5';
            offset = 3;
        }
        if (_ddd == 0)
        {
            // Nationwide 8-digit number: "4004-0001", "40040001", "+5540040001".
            WriteSubscriber(destination[offset..]);
            if (form != Form.Display)
            {
                return offset + 8;
            }
            destination[8] = destination[7];
            destination[7] = destination[6];
            destination[6] = destination[5];
            destination[5] = destination[4];
            destination[4] = '-';
            return 9;
        }
        // "0X00" service: "0800 123 4567", "08001234567", "+558001234567".
        if (form != Form.E164)
        {
            destination[offset++] = '0';
        }
        destination[offset++] = (char)('0' + _ddd);
        destination[offset++] = '0';
        destination[offset++] = '0';
        if (form != Form.Display)
        {
            WriteSubscriber(destination[offset..]);
            return offset + 7;
        }
        destination[offset++] = ' ';
        WriteSubscriber(destination[offset..]);
        // "0800 1234567" → "0800 123 4567": shift the last 4 digits right by one.
        destination[12] = destination[11];
        destination[11] = destination[10];
        destination[10] = destination[9];
        destination[9] = destination[8];
        destination[8] = ' ';
        return 13;
    }
}
