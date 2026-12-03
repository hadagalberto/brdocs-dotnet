# BrDocs.QrCode

A complete, dependency-free ISO/IEC 18004 QR Code encoder (byte and alphanumeric modes, versions
1–40, error correction L/M/Q/H, all eight masks) with SVG and PNG output, plus
`PixPayload.ToQrSvg()` for [BrDocs](https://github.com/hadagalberto/brdocs-dotnet) Pix BR Codes.

```csharp
using BrDocs;
using BrDocs.QrCode;

string svg = PixPayload.Parse(brCode).ToQrSvg();
byte[] png = QrCode.Encode("https://example.com").ToPng();
```

Documentation: <https://github.com/hadagalberto/brdocs-dotnet#readme>. License: MIT.
