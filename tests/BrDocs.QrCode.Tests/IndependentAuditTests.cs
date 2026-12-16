using Xunit;

namespace BrDocs.QrCode.Tests;

public sealed class IndependentAuditTests
{
    [Fact]
    public void Non_ascii_text_carries_the_utf8_ECI_segment_and_reserves_its_bits()
    {
        // ISO/IEC 18004: mask 0 inverts cells where (row + column) is even.
        // Data starts at the lower right, two columns at a time. ECI mode is
        // 0111 and its one-byte UTF-8 assignment is 26. The next mode is byte (0100).
        QrCode symbol = QrCode.Encode("é", QrErrorCorrection.M, new QrEncoderOptions { Version = 1, Mask = 0 });
        bool[,] matrix = symbol.Matrix;
        int header = 0;
        for (int row = 20; row >= 13; row--)
        {
            for (int column = 20; column >= 19; column--)
            {
                bool dark = matrix[row, column] ^ ((row + column) % 2 == 0);
                header = (header << 1) | (dark ? 1 : 0);
            }
        }
        Assert.Equal(0x71A4, header);
        // Version 1-M holds 128 data bits. 12 ECI + 12 byte header + 14 UTF-8
        // bytes needs 136 bits, so seven copies of U+00E9 require version 2.
        Assert.Equal(2, QrCode.Encode("ééééééé").Version);
        Assert.Throws<ArgumentException>(() => QrCode.Encode("a\uD800"));
    }

    [Theory]
    [InlineData(int.MaxValue, 4)]
    [InlineData(4, int.MaxValue)]
    [InlineData(4, 300)]
    public void Png_rejects_unsafe_dimensions_before_creating_scanlines(int quietZone, int modulePixels)
    {
        // W3C PNG §11.2.2 requires positive, accurate IHDR dimensions. For a
        // version-1 symbol, the last case is (21 + 8) × 300 = 8700 pixels,
        // over the renderer's 8192 limit. The other cases overflow Int32.
        QrCode qr = QrCode.Encode("HELLO");
        QrRenderOptions options = new() { QuietZoneModules = quietZone, ModulePixels = modulePixels };
        Assert.Throws<ArgumentOutOfRangeException>(() => qr.ToPng(options));
    }

    [Fact]
    public void Svg_dimensions_and_offsets_do_not_wrap()
    {
        // A version-1 QR has 21 modules per side (DENSO WAVE version table).
        // With Int32.MaxValue quiet modules per side, width = 21 + 4294967294.
        string svg = QrCode.Encode("HELLO").ToSvg(new QrRenderOptions { QuietZoneModules = int.MaxValue });
        Assert.Contains("viewBox=\"0 0 4294967315 4294967315\"", svg, StringComparison.Ordinal);
        Assert.Contains("M2147483647 2147483647h1v1h-1z", svg, StringComparison.Ordinal);
    }
}
