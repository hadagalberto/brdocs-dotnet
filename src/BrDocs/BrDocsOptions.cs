namespace BrDocs;

/// <summary>Process-wide BrDocs settings.</summary>
public static class BrDocsOptions
{
    /// <summary>The <see cref="AppContext"/> switch that sets the initial value of <see cref="IncludeValuesInExceptions"/>.</summary>
    public const string IncludeValuesInExceptionsSwitch = "BrDocs.IncludeValuesInExceptions";

    private static volatile bool s_includeValuesInExceptions =
        AppContext.TryGetSwitch(IncludeValuesInExceptionsSwitch, out bool enabled) && enabled;

    /// <summary>
    /// Whether diagnostics show an unmasked preview of personal identifiers (CPF, CNH, Título de
    /// Eleitor, PIS/PASEP/NIT, RENAVAM, CNS, phone numbers and Pix keys) and Pix BR Codes.
    /// By default, personal identifiers are masked (<c>'529.***.***-26' is not a valid CPF</c>)
    /// and Pix BR Code diagnostics omit the input. The initial value comes from the
    /// <see cref="IncludeValuesInExceptionsSwitch"/> <see cref="AppContext"/> switch.
    /// </summary>
    /// <remarks>
    /// CNPJ, CEP, Inscrição Estadual, boleto, arrecadação, DF-e access keys and plates keep their
    /// usual previews. Pix charge location errors omit the URL.
    /// </remarks>
    public static bool IncludeValuesInExceptions
    {
        get => s_includeValuesInExceptions;
        set => s_includeValuesInExceptions = value;
    }
}
