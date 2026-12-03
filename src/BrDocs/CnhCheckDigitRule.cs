namespace BrDocs;

/// <summary>
/// Selects how <see cref="Cnh"/> computes the second check digit when the first weighted sum leaves
/// a remainder of 10 — the only branch on which published CNH validators disagree.
/// </summary>
/// <remarks>
/// <para>
/// No SENATRAN/DENATRAN or Detran publication of the CNH check-digit weights was found: Resolução
/// CONTRAN nº 886/2021 (art. 4º) and nº 1.020/2025 (art. 10) fix only the layout "nove caracteres e
/// dois dígitos verificadores", and there is no public dataset of issued numbers to test against
/// (they are personal data). Both rules agree on every number whose first remainder is not 10
/// (about 91% of all numbers). See <c>docs/verification.md</c>.
/// </para>
/// </remarks>
public enum CnhCheckDigitRule
{
    /// <summary>
    /// The default: when the first remainder is 10, DV1 is 0 and DV2 is computed with a
    /// compensation of 2 (<c>(sum2 % 11) − 2</c>, plus 11 when negative). This is the algorithm
    /// most validators attribute to DENATRAN (2002) and the one BrDocs has always used.
    /// </summary>
    Denatran2002WithDecrement = 0,

    /// <summary>
    /// DV2 is <c>sum2 % 11</c> (10 gives 0) with no compensation, as implemented by
    /// DocsBRValidator 1.4.2. Choose it when your issuing system is known to use this variant.
    /// </summary>
    NoDecrement = 1,
}
