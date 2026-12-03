namespace BrDocs;

/// <summary>
/// Why a Pix BR Code failed validation — the first failure found by
/// <see cref="PixPayload.TryParse(ReadOnlySpan{char}, out PixPayload?, out PixParseError)"/> and
/// <see cref="PixPayload.Validate(ReadOnlySpan{char})"/>.
/// </summary>
public enum PixParseErrorCode
{
    /// <summary>The payload is valid.</summary>
    None = 0,
    /// <summary>The payload is empty.</summary>
    Empty,
    /// <summary>The payload ends in the middle of a four-character TLV header.</summary>
    TruncatedHeader,
    /// <summary>A data object ID is not two digits, or is not defined at the root level.</summary>
    InvalidId,
    /// <summary>A data object length is not two digits.</summary>
    InvalidLength,
    /// <summary>A declared value length runs past the end of the payload or template.</summary>
    TruncatedValue,
    /// <summary>The same data object ID appears twice at the same level.</summary>
    DuplicateId,
    /// <summary>The payload format indicator (field 00) is not the first data object.</summary>
    FormatIndicatorNotFirst,
    /// <summary>The payload format indicator (field 00) is not <c>01</c>.</summary>
    FormatIndicatorInvalid,
    /// <summary>The point of initiation method (field 01) is not <c>11</c> or <c>12</c>.</summary>
    InitiationMethodInvalid,
    /// <summary>A root data object uses an ID reserved for future use (65–79).</summary>
    ReservedId,
    /// <summary>The CRC (field 63) is missing.</summary>
    CrcMissing,
    /// <summary>Data follows the CRC (field 63).</summary>
    CrcNotLast,
    /// <summary>The CRC (field 63) is not four uppercase hexadecimal digits.</summary>
    CrcInvalidHex,
    /// <summary>The CRC-16/CCITT-FALSE does not match the payload.</summary>
    CrcMismatch,
    /// <summary>No merchant account template (26–51) carries the <c>br.gov.bcb.pix</c> GUI.</summary>
    MerchantAccountMissing,
    /// <summary>A merchant account template has no GUI sub-field 00.</summary>
    MerchantAccountGuiMissing,
    /// <summary>A merchant account GUI is longer than 32 characters.</summary>
    MerchantAccountGuiTooLong,
    /// <summary>The Pix merchant account carries neither a key (01) nor a location URL (25).</summary>
    MerchantAccountIncomplete,
    /// <summary>The Pix merchant account carries both a key (01) and a location URL (25).</summary>
    KeyAndLocationConflict,
    /// <summary>The Pix key (sub-field 01) is not a valid key.</summary>
    KeyInvalid,
    /// <summary>The payload location URL (sub-field 25) is invalid.</summary>
    LocationInvalid,
    /// <summary>The additional information (sub-field 02) is empty, too long or not printable ASCII.</summary>
    DescriptionInvalid,
    /// <summary>A field 62 sub-field holds a character outside printable ASCII.</summary>
    AdditionalDataInvalid,
    /// <summary>The withdrawal facilitator (sub-field 03) is not 8 digits.</summary>
    WithdrawalFacilitatorInvalid,
    /// <summary>The merchant category code (field 52) is missing.</summary>
    MccMissing,
    /// <summary>The merchant category code (field 52) is not 4 digits.</summary>
    MccInvalid,
    /// <summary>The transaction currency (field 53) is missing.</summary>
    CurrencyMissing,
    /// <summary>The transaction currency (field 53) is not <c>986</c>.</summary>
    CurrencyInvalid,
    /// <summary>The transaction amount (field 54) is malformed.</summary>
    AmountInvalid,
    /// <summary>The country code (field 58) is missing.</summary>
    CountryMissing,
    /// <summary>The country code (field 58) is not <c>BR</c>.</summary>
    CountryInvalid,
    /// <summary>The merchant name (field 59) is missing or empty.</summary>
    MerchantNameMissing,
    /// <summary>The merchant name (field 59) is longer than 25 characters or not printable ASCII.</summary>
    MerchantNameInvalid,
    /// <summary>The merchant city (field 60) is missing or empty.</summary>
    MerchantCityMissing,
    /// <summary>The merchant city (field 60) is longer than 15 characters or not printable ASCII.</summary>
    MerchantCityInvalid,
    /// <summary>Field 62 uses a sub-field ID outside 01–09 and 50–99.</summary>
    AdditionalDataIdInvalid,
    /// <summary>A field 62 sub-field 01–09 is longer than 25 characters.</summary>
    AdditionalDataTooLong,
    /// <summary>The txid (field 62 sub-field 05) is not 1–25 letters or digits, or <c>***</c>.</summary>
    TxidInvalid,
    /// <summary>A static payload has no Reference Label (field 62 sub-field 05).</summary>
    TxidMissing,
    /// <summary>An unreserved template (80–99) has no valid GUI sub-field 00.</summary>
    UnreservedGuiInvalid,
    /// <summary>A template value is not fully consumed by its child data objects.</summary>
    TemplateTrailingData,
}

/// <summary>
/// The reason a Pix BR Code is invalid: a machine-readable <see cref="Code"/>, the
/// <see cref="Position"/> where the offending data object starts and a human-readable
/// <see cref="Message"/> (the same text <see cref="PixPayload.Parse(string)"/> puts in its
/// <see cref="FormatException"/>).
/// </summary>
/// <param name="Code">The failure; <see cref="PixParseErrorCode.None"/> for a valid payload.</param>
/// <param name="Position">
/// The zero-based index where the top-level data object holding the problem starts (for a problem
/// inside a template such as field 26 or 62, the index of that template's ID), or <c>-1</c> when a
/// required data object is missing and when the payload is valid.
/// </param>
/// <param name="Message">A human-readable description; empty for a valid payload.</param>
public readonly record struct PixParseError(PixParseErrorCode Code, int Position, string Message)
{
    /// <summary>Whether this value describes a valid payload (no error).</summary>
    public bool IsValid => Code == PixParseErrorCode.None;
}
