using System.Buffers;
using System.Text;

namespace BrDocs;

/// <summary>
/// CRC-16/CCITT-FALSE — the checksum of the BR Code field 63: polynomial 0x1021, initial value
/// 0xFFFF, no reflection and no final XOR, written as four uppercase hexadecimal digits and
/// computed over every character of the payload up to and including the "6304" header.
/// </summary>
/// <remarks>
/// Source: Banco Central do Brasil, "Manual de Padrões para Iniciação do Pix", section 2.6.3
/// ("Polinômio 0x1021, C.I. 0xFFFF", with the checksum covering the payload including "6304"),
/// following the EMV® QRCPS-MPM annex.
/// </remarks>
internal static class Crc16
{
    /// <summary>
    /// Computes the CRC-16/CCITT-FALSE of the UTF-8 bytes, allocation-free.
    /// </summary>
    /// <remarks>
    /// EMV QRCPS-MPM v1.1 §§4.4 and 4.11: the CRC also covers Unicode data in optional
    /// language fields. An unpaired UTF-16 surrogate cannot be encoded losslessly.
    /// </remarks>
    internal static bool TryCompute(ReadOnlySpan<char> value, out ushort crc)
    {
        crc = 0xFFFF;
        Span<byte> encoded = stackalloc byte[4];
        while (!value.IsEmpty)
        {
            if (char.IsAscii(value[0]))
            {
                crc = Append(crc, (byte)value[0]);
                value = value[1..];
                continue;
            }
            if (Rune.DecodeFromUtf16(value, out Rune rune, out int consumed) != OperationStatus.Done)
            {
                return false;
            }
            int written = rune.EncodeToUtf8(encoded);
            foreach (byte octet in encoded[..written])
            {
                crc = Append(crc, octet);
            }
            value = value[consumed..];
        }
        return true;
    }

    private static ushort Append(ushort crc, byte octet)
    {
        crc ^= (ushort)(octet << 8);
        for (int bit = 0; bit < 8; bit++)
        {
            crc = (crc & 0x8000) != 0 ? (ushort)((crc << 1) ^ 0x1021) : (ushort)(crc << 1);
        }
        return crc;
    }

    /// <summary>Writes <paramref name="crc"/> as four uppercase hexadecimal digits, e.g. "1D3D".</summary>
    /// <remarks>Must not be called with a destination shorter than 4 characters.</remarks>
    internal static void WriteHex(Span<char> destination, ushort crc)
    {
        destination[0] = HexDigit(crc >> 12);
        destination[1] = HexDigit((crc >> 8) & 0xF);
        destination[2] = HexDigit((crc >> 4) & 0xF);
        destination[3] = HexDigit(crc & 0xF);
    }

    private static char HexDigit(int value) => (char)(value < 10 ? '0' + value : 'A' + value - 10);
}
