namespace BrDocs;

/// <summary>The kind of a <see cref="TelefoneBr"/> number.</summary>
public enum TelefoneBrKind
{
    /// <summary>A geographic fixed line: DDD + 8 digits starting with 2–6.</summary>
    Fixed = 0,

    /// <summary>A geographic mobile number: DDD + 9 digits starting with 9.</summary>
    Mobile = 1,

    /// <summary>
    /// A non-geographic number without a DDD: <c>0800</c>/<c>0300</c>/<c>0500</c>/<c>0900</c> +
    /// 7 digits, or a nationwide 8-digit <c>3003</c>/<c>4003</c>/<c>4004</c>/<c>4020</c>/<c>4062</c>
    /// number.
    /// </summary>
    NonGeographic = 2,
}
