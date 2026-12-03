namespace BrDocs;

/// <summary>
/// The DF-e (Documento Fiscal Eletrônico) models whose 44-character access key
/// (<see cref="ChaveAcesso"/>) shares the NF-e layout. Each member's numeric value is the
/// <c>mod</c> code written in positions 21–22 of the key.
/// </summary>
/// <remarks>
/// Other DF-e models are deliberately not listed: BP-e (63) and the models that carry
/// <c>nSiteAutoriz</c> inside the key (NFCom 62, NF3e 66 and later ones) are out of scope, and
/// the CF-e SAT (59) uses a different key layout. <see cref="ChaveAcesso"/> rejects their keys.
/// </remarks>
public enum ModeloDfe
{
    /// <summary>NF-e — Nota Fiscal Eletrônica (model 55).</summary>
    Nfe = 55,

    /// <summary>CT-e — Conhecimento de Transporte Eletrônico (model 57).</summary>
    Cte = 57,

    /// <summary>MDF-e — Manifesto Eletrônico de Documentos Fiscais (model 58).</summary>
    Mdfe = 58,

    /// <summary>NFC-e — Nota Fiscal de Consumidor Eletrônica (model 65).</summary>
    Nfce = 65,

    /// <summary>CT-e OS — Conhecimento de Transporte Eletrônico para Outros Serviços (model 67).</summary>
    CteOs = 67,
}
