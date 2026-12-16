# BrDocs.QrCode

A complete, dependency-free ISO/IEC 18004 QR Code encoder (byte and alphanumeric modes, versions
1–40, error correction L/M/Q/H, all eight masks) with SVG and PNG output, plus
`PixPayload.ToQrSvg()` for [BrDocs](https://github.com/hadagalberto/brdocs-dotnet) Pix BR Codes.

```csharp
using System;
using BrDocs;
using BrDocs.QrCode;

PixPayload pix = PixPayload.CreateStatic("payer@example.com", "LOJA TESTE", "BRASILIA").Build();
string svg = pix.ToQrSvg();
byte[] png = QrCode.Encode("https://example.com").ToPng();
Console.WriteLine(svg.StartsWith("<svg ", StringComparison.Ordinal)); // True
Console.WriteLine(Convert.ToHexString(png.AsSpan(0, 8))); // 89504E470D0A1A0A
```

PNG images are limited to 8192 pixels per side.

Documentation: <https://github.com/hadagalberto/brdocs-dotnet#readme>. License: MIT.
