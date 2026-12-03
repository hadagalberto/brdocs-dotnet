using Xunit;

namespace BrDocs.Tests;

/// <summary>
/// 2026-12 review, P2-5: <see cref="PixPayload.TryParse(ReadOnlySpan{char}, out PixPayload?, out PixParseError)"/>
/// reports why and where a BR Code is invalid. Every payload below is derived from the BCB manual
/// example (<see cref="V"/>); CRCs are repaired with the suite's independent CRC16/CCITT-FALSE
/// oracle. Expected positions are read off the layout of <see cref="V"/>:
/// <c>000201</c> @0, <c>26…</c> @6 (62 chars), <c>52040000</c> @68, <c>5303986</c> @76,
/// <c>5802BR</c> @83, <c>5913Fulano de Tal</c> @89, <c>6008BRASILIA</c> @106,
/// <c>62070503***</c> @118, <c>63041D3D</c> @129, end @137. Position −1 means "a required
/// field is missing".
/// </summary>
public sealed class PixParseErrorTests
{
    private const string V =
        "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***63041D3D";

    private const string Key = "123e4567-e12b-12d1-a456-426655440000";

    private static string Gui => Oracles.Tlv("00", "br.gov.bcb.pix");

    private static string Mai(string content) => Fix(V[..6] + Oracles.Tlv("26", content) + V[68..]);

    private static string Fix(string payload) => Oracles.FixCrc(payload);

    private static string Swap(string old, string @new) => Fix(V.Replace(old, @new, StringComparison.Ordinal));

    public static TheoryData<PixParseErrorCode, string, int> Cases => new()
    {
        { PixParseErrorCode.None, V, -1 },
        { PixParseErrorCode.Empty, "", -1 },
        { PixParseErrorCode.TruncatedHeader, "000201123", 6 },
        { PixParseErrorCode.InvalidId, "000201AB04", 6 },
        { PixParseErrorCode.InvalidLength, "00020126AB", 6 },
        { PixParseErrorCode.TruncatedValue, "0002012699x", 6 },
        { PixParseErrorCode.DuplicateId, "000201000201", 6 },
        { PixParseErrorCode.FormatIndicatorNotFirst, "52040000000201", 0 },
        { PixParseErrorCode.FormatIndicatorInvalid, Fix("000202" + V[6..]), 0 },
        { PixParseErrorCode.InitiationMethodInvalid, Fix("000201" + "010213" + V[6..]), 6 },
        { PixParseErrorCode.ReservedId, Fix(V[..129] + "6501X" + V[129..]), 129 },
        { PixParseErrorCode.CrcMissing, V[..129], -1 },
        { PixParseErrorCode.CrcNotLast, V + "5802BR", 137 },
        { PixParseErrorCode.CrcInvalidHex, V[..133] + "1d3d", 129 },
        { PixParseErrorCode.CrcMismatch, V[..133] + "0000", 129 },
        { PixParseErrorCode.MerchantAccountMissing, Fix(V[..6] + V[68..]), -1 },
        { PixParseErrorCode.MerchantAccountGuiMissing, Mai(Oracles.Tlv("01", Key)), 6 },
        { PixParseErrorCode.MerchantAccountGuiTooLong, Mai(Oracles.Tlv("00", new string('g', 33)) + Oracles.Tlv("01", Key)), 6 },
        { PixParseErrorCode.MerchantAccountIncomplete, Mai(Gui), 6 },
        { PixParseErrorCode.KeyAndLocationConflict, Mai(Gui + Oracles.Tlv("01", Key) + Oracles.Tlv("25", "pix.example.com/x")), 6 },
        { PixParseErrorCode.KeyInvalid, Mai(Gui + Oracles.Tlv("01", "not a key")), 6 },
        { PixParseErrorCode.LocationInvalid, Mai(Gui + Oracles.Tlv("25", "https://pix.example.com/x")), 6 },
        { PixParseErrorCode.DescriptionInvalid, Mai(Gui + Oracles.Tlv("01", Key) + "0200"), 6 },
        { PixParseErrorCode.WithdrawalFacilitatorInvalid, Mai(Gui + Oracles.Tlv("01", Key) + Oracles.Tlv("03", "123")), 6 },
        { PixParseErrorCode.AdditionalDataInvalid, Swap("62070503***", Oracles.Tlv("62", "0503***" + Oracles.Tlv("51", "café"))), 118 },
        { PixParseErrorCode.MccMissing, Swap("52040000", ""), -1 },
        { PixParseErrorCode.MccInvalid, Swap("52040000", "5204000A"), 68 },
        { PixParseErrorCode.CurrencyMissing, Swap("5303986", ""), -1 },
        { PixParseErrorCode.CurrencyInvalid, Swap("5303986", "5303985"), 76 },
        { PixParseErrorCode.AmountInvalid, Fix(V[..83] + "54041,00" + V[83..]), 83 },
        { PixParseErrorCode.CountryMissing, Swap("5802BR", ""), -1 },
        { PixParseErrorCode.CountryInvalid, Swap("5802BR", "5802US"), 83 },
        { PixParseErrorCode.MerchantNameMissing, Swap("5913Fulano de Tal", "5900"), 89 },
        { PixParseErrorCode.MerchantNameInvalid, Swap("5913Fulano de Tal", Oracles.Tlv("59", new string('F', 26))), 89 },
        { PixParseErrorCode.MerchantCityMissing, Swap("6008BRASILIA", "6000"), 106 },
        { PixParseErrorCode.MerchantCityInvalid, Swap("6008BRASILIA", Oracles.Tlv("60", new string('C', 16))), 106 },
        { PixParseErrorCode.AdditionalDataIdInvalid, Swap("62070503***", Oracles.Tlv("62", Oracles.Tlv("12", "***"))), 118 },
        { PixParseErrorCode.AdditionalDataTooLong, Swap("62070503***", Oracles.Tlv("62", Oracles.Tlv("05", new string('T', 26)))), 118 },
        { PixParseErrorCode.TxidInvalid, Swap("62070503***", Oracles.Tlv("62", Oracles.Tlv("05", "PEDIDO-1"))), 118 },
        { PixParseErrorCode.TxidMissing, Swap("62070503***", ""), -1 },
        { PixParseErrorCode.UnreservedGuiInvalid, Fix(V[..129] + Oracles.Tlv("80", Oracles.Tlv("01", "AAAA")) + "63040000"), 129 },
        { PixParseErrorCode.TemplateTrailingData, Swap("62070503***", Oracles.Tlv("62", "0503***x")), 118 },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Every_Error_Code_Is_Reachable(PixParseErrorCode code, string payload, int position)
    {
        bool parsed = PixPayload.TryParse(payload, out PixPayload? result, out PixParseError error);
        Assert.Equal(code, error.Code);
        Assert.Equal(position, error.Position);
        Assert.Equal(error, PixPayload.Validate(payload));
        if (code == PixParseErrorCode.None)
        {
            Assert.True(parsed);
            Assert.NotNull(result);
            Assert.True(error.IsValid);
            Assert.Equal(string.Empty, error.Message);
            return;
        }
        Assert.False(parsed);
        Assert.Null(result);
        Assert.False(error.IsValid);
        Assert.False(string.IsNullOrWhiteSpace(error.Message));
        Assert.Equal(error.Message, Assert.Throws<FormatException>(() => PixPayload.Parse(payload)).Message);
    }

    [Fact]
    public void The_Cases_Cover_Every_Enum_Value()
    {
        HashSet<PixParseErrorCode> covered = Cases.Select(row => (PixParseErrorCode)row[0]).ToHashSet();
        Assert.Equal(Enum.GetValues<PixParseErrorCode>().ToHashSet(), covered);
    }
}
