namespace BrDocs;

/// <summary>
/// The 27 Brazilian federative units (26 states and the Distrito Federal). Each member's numeric
/// value is its IBGE code — the same <c>cUF</c> used in DF-e access keys (NF-e, CT-e, MDF-e).
/// </summary>
/// <remarks>
/// Codes from the IBGE "Códigos dos municípios" table (first two digits of every municipality
/// code), reproduced in the NF-e Manual de Orientação do Contribuinte, Anexo I (tabela de UF).
/// </remarks>
public enum Uf
{
    /// <summary>Rondônia (IBGE 11).</summary>
    RO = 11,
    /// <summary>Acre (IBGE 12).</summary>
    AC = 12,
    /// <summary>Amazonas (IBGE 13).</summary>
    AM = 13,
    /// <summary>Roraima (IBGE 14).</summary>
    RR = 14,
    /// <summary>Pará (IBGE 15).</summary>
    PA = 15,
    /// <summary>Amapá (IBGE 16).</summary>
    AP = 16,
    /// <summary>Tocantins (IBGE 17).</summary>
    TO = 17,
    /// <summary>Maranhão (IBGE 21).</summary>
    MA = 21,
    /// <summary>Piauí (IBGE 22).</summary>
    PI = 22,
    /// <summary>Ceará (IBGE 23).</summary>
    CE = 23,
    /// <summary>Rio Grande do Norte (IBGE 24).</summary>
    RN = 24,
    /// <summary>Paraíba (IBGE 25).</summary>
    PB = 25,
    /// <summary>Pernambuco (IBGE 26).</summary>
    PE = 26,
    /// <summary>Alagoas (IBGE 27).</summary>
    AL = 27,
    /// <summary>Sergipe (IBGE 28).</summary>
    SE = 28,
    /// <summary>Bahia (IBGE 29).</summary>
    BA = 29,
    /// <summary>Minas Gerais (IBGE 31).</summary>
    MG = 31,
    /// <summary>Espírito Santo (IBGE 32).</summary>
    ES = 32,
    /// <summary>Rio de Janeiro (IBGE 33).</summary>
    RJ = 33,
    /// <summary>São Paulo (IBGE 35).</summary>
    SP = 35,
    /// <summary>Paraná (IBGE 41).</summary>
    PR = 41,
    /// <summary>Santa Catarina (IBGE 42).</summary>
    SC = 42,
    /// <summary>Rio Grande do Sul (IBGE 43).</summary>
    RS = 43,
    /// <summary>Mato Grosso do Sul (IBGE 50).</summary>
    MS = 50,
    /// <summary>Mato Grosso (IBGE 51).</summary>
    MT = 51,
    /// <summary>Goiás (IBGE 52).</summary>
    GO = 52,
    /// <summary>Distrito Federal (IBGE 53).</summary>
    DF = 53,
}

/// <summary>Allocation-free helpers for <see cref="Uf"/>.</summary>
public static class UfExtensions
{
    /// <summary>Gets the two-letter abbreviation of the federative unit (e.g. <c>"SP"</c>).</summary>
    /// <param name="uf">The federative unit.</param>
    /// <returns>The uppercase abbreviation.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="uf"/> is not a defined member.</exception>
    public static string ToAbbreviation(this Uf uf) => uf switch
    {
        Uf.RO => "RO",
        Uf.AC => "AC",
        Uf.AM => "AM",
        Uf.RR => "RR",
        Uf.PA => "PA",
        Uf.AP => "AP",
        Uf.TO => "TO",
        Uf.MA => "MA",
        Uf.PI => "PI",
        Uf.CE => "CE",
        Uf.RN => "RN",
        Uf.PB => "PB",
        Uf.PE => "PE",
        Uf.AL => "AL",
        Uf.SE => "SE",
        Uf.BA => "BA",
        Uf.MG => "MG",
        Uf.ES => "ES",
        Uf.RJ => "RJ",
        Uf.SP => "SP",
        Uf.PR => "PR",
        Uf.SC => "SC",
        Uf.RS => "RS",
        Uf.MS => "MS",
        Uf.MT => "MT",
        Uf.GO => "GO",
        Uf.DF => "DF",
        _ => throw new ArgumentOutOfRangeException(nameof(uf), uf, "Not a Brazilian federative unit."),
    };

    /// <summary>
    /// Parses a two-letter abbreviation (case-insensitive, surrounding whitespace ignored).
    /// </summary>
    /// <param name="value">The abbreviation, e.g. <c>"sp"</c> or <c>" DF "</c>.</param>
    /// <param name="uf">The federative unit when recognized; <see langword="default"/> otherwise.</param>
    /// <returns><see langword="true"/> when <paramref name="value"/> names one of the 27 units.</returns>
    /// <remarks>This method performs no allocations.</remarks>
    public static bool TryParseAbbreviation(ReadOnlySpan<char> value, out Uf uf)
    {
        uf = default;
        value = value.Trim();
        if (value.Length != 2 || !char.IsAsciiLetter(value[0]) || !char.IsAsciiLetter(value[1]))
        {
            return false;
        }
        char a = char.ToUpperInvariant(value[0]);
        char b = char.ToUpperInvariant(value[1]);
        foreach (Uf candidate in s_all)
        {
            string abbreviation = candidate.ToAbbreviation();
            if (abbreviation[0] == a && abbreviation[1] == b)
            {
                uf = candidate;
                return true;
            }
        }
        return false;
    }

    /// <summary>Maps an IBGE UF code (11–53) to its federative unit.</summary>
    /// <param name="code">The two-digit IBGE code, e.g. <c>35</c> for São Paulo.</param>
    /// <param name="uf">The federative unit when the code exists; <see langword="default"/> otherwise.</param>
    /// <returns><see langword="true"/> when <paramref name="code"/> is one of the 27 IBGE UF codes.</returns>
    public static bool TryFromIbgeCode(int code, out Uf uf)
    {
        foreach (Uf candidate in s_all)
        {
            if ((int)candidate == code)
            {
                uf = candidate;
                return true;
            }
        }
        uf = default;
        return false;
    }

    /// <summary>Whether <paramref name="uf"/> is one of the 27 defined federative units.</summary>
    /// <param name="uf">The value to check.</param>
    /// <returns><see langword="true"/> for a defined member.</returns>
    public static bool IsDefined(this Uf uf) => TryFromIbgeCode((int)uf, out _);

    private static readonly Uf[] s_all =
    {
        Uf.RO, Uf.AC, Uf.AM, Uf.RR, Uf.PA, Uf.AP, Uf.TO, Uf.MA, Uf.PI, Uf.CE, Uf.RN, Uf.PB, Uf.PE, Uf.AL,
        Uf.SE, Uf.BA, Uf.MG, Uf.ES, Uf.RJ, Uf.SP, Uf.PR, Uf.SC, Uf.RS, Uf.MS, Uf.MT, Uf.GO, Uf.DF,
    };
}
