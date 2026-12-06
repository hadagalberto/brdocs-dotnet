namespace BrDocs;

/// <summary>
/// Validation of the payload location URLs of fields 26-25 (dynamic QR codes) and 80-25
/// (recurrence parameters, QR code composto).
/// </summary>
/// <remarks>
/// The URLs, which the BCB manual calls "locations", must not include a protocol prefix, are
/// limited to 77 characters, and must respect the RFC 3986 character set (the manual refers to
/// the RFC for the URL formation rules, "Manual de Padrões para Iniciação do Pix", section 2.5.2).
/// </remarks>
internal static class PixLocation
{
    /// <summary>The maximum length of a location URL (Manual de Padrões para Iniciação do Pix, section 2.5.2).</summary>
    internal const int MaxLength = 77;

    /// <summary>
    /// Determines whether <paramref name="location"/> is a valid BR Code location URL: up to
    /// 77 characters, with a fully qualified DNS hostname and a nonempty charge path.
    /// </summary>
    /// <remarks>This method performs no allocations.</remarks>
    internal static bool IsValid(ReadOnlySpan<char> location)
    {
        if (location.IsEmpty || location.Length > MaxLength)
        {
            return false;
        }
        int pathStart = location.IndexOf('/');
        if (pathStart < 0 || pathStart == location.Length - 1
            || location[pathStart + 1] == '?' || !IsQualifiedHost(location[..pathStart]))
        {
            return false;
        }
        for (int i = pathStart + 1; i < location.Length; i++)
        {
            char c = location[i];
            if (c == '%')
            {
                // A percent-escape takes two hexadecimal digits (RFC 3986 pct-encoded).
                if (i + 2 >= location.Length || !char.IsAsciiHexDigit(location[i + 1]) || !char.IsAsciiHexDigit(location[i + 2]))
                {
                    return false;
                }
                i += 2;
            }
            else if (!IsUriChar(c))
            {
                return false;
            }
        }
        return true;
    }

    // BCB Manual de Segurança do SFN, vol. II §4: fqdnPspRecebedor/[endpoint/]token,
    // using HTTPS. RFC 1123 §2.1 permits letters, digits and interior hyphens in host labels.
    private static bool IsQualifiedHost(ReadOnlySpan<char> host)
    {
        if (!host.IsEmpty && host[^1] == '.')
        {
            host = host[..^1];
        }
        bool hasDot = false;
        while (true)
        {
            int dot = host.IndexOf('.');
            ReadOnlySpan<char> label = dot < 0 ? host : host[..dot];
            if (label.Length is 0 or > 63 || !char.IsAsciiLetterOrDigit(label[0]) || !char.IsAsciiLetterOrDigit(label[^1]))
            {
                return false;
            }
            bool hasLetter = false;
            foreach (char c in label)
            {
                if (!char.IsAsciiLetterOrDigit(c) && c != '-')
                {
                    return false;
                }
                hasLetter |= char.IsAsciiLetter(c);
            }
            if (dot < 0)
            {
                return hasDot && hasLetter;
            }
            hasDot = true;
            host = host[(dot + 1)..];
        }
    }

    /// <summary>
    /// Strips a leading HTTPS scheme from <paramref name="location"/> — the BR Code
    /// must not include the protocol prefix, so builders accept "https://pix.example.com/…" and
    /// encode "pix.example.com/…".
    /// </summary>
    internal static ReadOnlySpan<char> StripProtocolPrefix(ReadOnlySpan<char> location)
        => location.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? location[8..] : location;

    // RFC 3986 §§3.3–3.4: pchar, slash and question mark, with percent escapes checked above.
    private static bool IsUriChar(char c)
        => char.IsAsciiLetterOrDigit(c) || c is '-' or '.' or '_' or '~' or ':' or '/' or '?' or '@'
            or '!' or '$' or '&' or '\'' or '(' or ')' or '*' or '+' or ',' or ';' or '=';
}
