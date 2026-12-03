namespace BrDocs;

/// <summary>Process-wide BrDocs settings.</summary>
public static class BrDocsOptions
{
    /// <summary>The <see cref="AppContext"/> switch that sets the initial value of <see cref="IncludeValuesInExceptions"/>.</summary>
    public const string IncludeValuesInExceptionsSwitch = "BrDocs.IncludeValuesInExceptions";

    private static volatile bool s_includeValuesInExceptions =
        AppContext.TryGetSwitch(IncludeValuesInExceptionsSwitch, out bool enabled) && enabled;

    /// <summary>
    /// Whether <see cref="FormatException"/> messages for personal identifiers (CPF, CNH, Título de
    /// Eleitor, PIS/PASEP/NIT, RENAVAM, CNS and phone numbers) contain the full input. Off by
    /// default: the middle of the value is masked (<c>'529.***.***-26' is not a valid CPF</c>), so
    /// messages that reach logs and APM tools do not carry personal data (LGPD). Turn it on only
    /// for local debugging. The initial value comes from the
    /// <see cref="IncludeValuesInExceptionsSwitch"/> <see cref="AppContext"/> switch.
    /// </summary>
    /// <remarks>
    /// Company and payment identifiers (CNPJ, CEP, Inscrição Estadual, boleto, arrecadação, DF-e
    /// access keys, plates and Pix payloads) are not personal data and are always shown.
    /// </remarks>
    public static bool IncludeValuesInExceptions
    {
        get => s_includeValuesInExceptions;
        set => s_includeValuesInExceptions = value;
    }
}
