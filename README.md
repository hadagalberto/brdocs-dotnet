# BrDocs

[![CI](https://github.com/hadagalberto/brdocs-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/hadagalberto/brdocs-dotnet/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/BrDocs.svg)](https://www.nuget.org/packages/BrDocs)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-8.0%20%7C%2010.0-5127D8.svg)](https://dotnet.microsoft.com/)

Production-grade .NET library for Brazilian documents and payment codes. Document value objects
provide `IsValid`, `TryParse`, `Parse`, formatted `ToString()`, unformatted `ToString("N")`,
`ISpanFormattable` and `ISpanParsable<T>` support. Validation is span-based and allocation-free,
culture-invariant, AOT- and trimming-compatible, and the core package has zero runtime dependencies.

Português: [README.pt-BR.md](README.pt-BR.md).

## Install

The packages are on NuGet ([`BrDocs`](https://www.nuget.org/packages/BrDocs)):

```bash
dotnet add package BrDocs
```

Add the satellite packages you need the same way (for example `dotnet add package BrDocs.Json`):

| Package | Contents |
|---|---|
| `BrDocs` | core: documents, boletos, Pix |
| `BrDocs.DataAnnotations` | `[Cpf]`, `[Cnpj]`, `[Cep]`, ... |
| `BrDocs.FluentValidation` | `MustBeCpf()`, `MustBeCnpj()`, ... |
| `BrDocs.Json` | System.Text.Json converters |
| `BrDocs.QrCode` | ISO/IEC 18004 QR Code + Pix SVG |
| `BrDocs.EntityFrameworkCore` | EF Core value converters + `AddBrDocsConventions()` |
| `BrDocs.OpenApi` | OpenAPI string schemas (`AddBrDocsSchemas()`, `net10.0` only) |

Targets `net8.0` and `net10.0` (`BrDocs.OpenApi`: `net10.0` only).

### Build from source

To try unreleased changes, build the packages from source and consume them from a local feed:

```shell
git clone https://github.com/hadagalberto/brdocs-dotnet.git
cd brdocs-dotnet
dotnet pack src/BrDocs/BrDocs.csproj -c Release -o ./artifacts
dotnet pack src/BrDocs.DataAnnotations/BrDocs.DataAnnotations.csproj -c Release -o ./artifacts
dotnet pack src/BrDocs.FluentValidation/BrDocs.FluentValidation.csproj -c Release -o ./artifacts
dotnet pack src/BrDocs.Json/BrDocs.Json.csproj -c Release -o ./artifacts
dotnet pack src/BrDocs.QrCode/BrDocs.QrCode.csproj -c Release -o ./artifacts
dotnet pack src/BrDocs.EntityFrameworkCore/BrDocs.EntityFrameworkCore.csproj -c Release -o ./artifacts
dotnet pack src/BrDocs.OpenApi/BrDocs.OpenApi.csproj -c Release -o ./artifacts
```

Then add `./artifacts` as a package source for your project only. Run this in your project's
folder: `dotnet new nugetconfig` creates a `nuget.config` there (nuget.org only), and
`--configfile nuget.config` adds the local feed to that file, so your user-wide NuGet
configuration is not changed:

```shell
dotnet new nugetconfig
dotnet nuget add source /path/to/brdocs-dotnet/artifacts --name brdocs-local --configfile nuget.config
dotnet add package BrDocs --version 0.1.0
```

Reference the other packages the same way, or reference the `src/*` projects directly with
`<ProjectReference>`.

## Supported documents

| Document | Type | Format | Check digits | `Generate()` |
|---|---|---|---|---|
| CPF | `Cpf` | `529.982.247-25` | mod 11 × 2 | `Generate()` |
| CNPJ (numeric) | `Cnpj` | `11.222.333/0001-81` | mod 11 × 2 | `Generate()` |
| CNPJ (alphanumeric) | `Cnpj` | `12.ABC.345/01DE-35` | mod 11 × 2 | `GenerateAlphanumeric()` |
| CEP | `Cep` | `01310-100` | none (structural) | `Generate()` |
| PIS/PASEP/NIT | `Pis` | `120.70458.82-4` | mod 11 | `Generate()` |
| Título de Eleitor | `TituloEleitor` | `1234 5678 20 97` | mod 11 × 2 | `Generate()` |
| CNH | `Cnh` | `026503064-61` | mod 11 × 2 [^cnh] | `Generate()` |
| RENAVAM | `Renavam` | `00639884962` | mod 11 | `Generate()` |
| Placa | `Placa` | `ABC-1234` / `ABC1D23` | none (structural) | `Generate()`, `GenerateLegacy()` |
| Telefone BR | `TelefoneBr` | `(11) 91234-5678` / `+5511912345678` | none (DDD list) | `Generate()`, `GenerateFixed()` |
| Boleto (FEBRABAN) | `Boleto` | 44-digit barcode / 47-digit linha digitável | mod 10 × 3 + mod 11 | `Generate()` |
| Arrecadação / convênio | `Arrecadacao` | 44-digit barcode / 48-digit linha | mod 10 or 11 (chosen by the 3rd digit) for the general DV and all 4 field DVs | `Generate()` |
| Inscrição Estadual | `InscricaoEstadual` | per UF, e.g. `110.042.490.114` (SP) | 27 SEFAZ rules | — |
| Pix BR Code | `PixPayload` | EMV® QRCPS-MPM TLV string | CRC16/CCITT-FALSE | builder |
| DF-e access key (NF-e, NFC-e, CT-e, CT-e OS, MDF-e) | `ChaveAcesso` | `5206 0433 0099 1100 2506 5501 2000 0007 8002 6730 1615` | mod 11 (ASCII − 48 for alphanumeric CNPJ) | `Generate()` |
| CNS (Cartão Nacional de Saúde) | `Cns` | `898 7654 3210 9870` | definitive: rebuilt from the base; provisional: Σ × 15..1 mod 11 | `Generate()`, `GenerateProvisional()` |

Document parsers ignore `.`, `-`, `/` and spaces (plus parentheses and a leading `+` for phones, and
case normalization for letters). Any other character is rejected. The all-zero defaults for
`Cep` and `Placa` are structurally valid. Other document defaults are invalid.

[^cnh]: The CNH check-digit rule is **unverified against issued documents**: no SENATRAN/Detran
    publication of the weights exists and there is no public dataset of CNH numbers. Validators
    disagree only when the first remainder is 10 (about 9% of numbers); BrDocs keeps the common
    "decrement" rule by default and offers `CnhCheckDigitRule.NoDecrement` (e.g.
    `Cnh.IsValid(value, CnhCheckDigitRule.NoDecrement)`). The Título de Eleitor rule, by contrast,
    was confirmed on 493,181 títulos from TSE open data — see [docs/verification.md](docs/verification.md).

## Quick start: documents

```csharp
using BrDocs;

bool ok = Cpf.IsValid("529.982.247-25");          // true
bool bad = Cpf.IsValid("111.111.111-11");         // false (reserved sequence)
Cpf cpf = Cpf.Parse("52998224725");
Console.WriteLine(cpf);                           // 529.982.247-25
Console.WriteLine(cpf.ToString("N"));             // 52998224725
Console.WriteLine(cpf.FiscalRegion);              // EsRj
Console.WriteLine(cpf.FiscalRegion.Ufs());        // ES, RJ
Console.WriteLine(Cpf.IsValid(Cpf.Generate().ToString())); // True (Generate makes a new valid CPF)
```

`IsValid(ReadOnlySpan<char>)`, `TryParse(ReadOnlySpan<char>, out T)` and `TryFormat(...)` allocate
nothing: they normalize into `stackalloc` buffers. `Parse` throws `FormatException` with a message
that shows the offending value; for personal identifiers (CPF, CNH, Título, PIS, RENAVAM, CNS and
phones) the middle of the value is masked (`'529.***.***-26' is not a valid CPF.`) so logs do not
collect personal data (LGPD). Pix BR Code diagnostics report the reason and position. Set
`BrDocsOptions.IncludeValuesInExceptions = true` (or the `BrDocs.IncludeValuesInExceptions`
AppContext switch) to remove masking and include a bounded BR Code preview while debugging. Every
value object also has a `TypeConverter`, so `IConfiguration` binding and property grids accept the
text forms.

### CNPJ, including the alphanumeric format

Since IN RFB nº 2.229/2024 (issued from July 2026) the CNPJ base may contain uppercase letters A–Z.
The base is 8 root characters + 4 branch characters and the check digits use each character's code
point minus 48 (`'A'` → 17), with weights `5,4,3,2,9,8,7,6,5,4,3,2` and
`6,5,4,3,2,9,8,7,6,5,4,3,2`. Lowercase input is normalized and punctuation is ignored.

```csharp
using BrDocs;

bool numeric = Cnpj.IsValid("11.222.333/0001-81");     // true
Cnpj alpha = Cnpj.Parse("12.ABC.345/01DE-35");          // official RFB vector
Console.WriteLine(alpha.IsAlphanumeric);                // True
Console.WriteLine(alpha.Root);                          // 12ABC345
Console.WriteLine(alpha.Branch);                        // 01DE
Console.WriteLine(alpha.IsHeadOffice);                  // False
Console.WriteLine(Cnpj.IsValid("12abc34501de35"));     // True (lowercase accepted)
Console.WriteLine(Cnpj.GenerateAlphanumeric().IsAlphanumeric); // True
```

### CEP, PIS, Título de Eleitor, CNH and RENAVAM

```csharp
using BrDocs;

Console.WriteLine(Cep.Parse("01310-100").Uf);                     // SP
Console.WriteLine(Pis.Parse("120.70458.82-4"));                   // 120.70458.82-4
TituloEleitor titulo = TituloEleitor.Parse("1234 5678 20 97");
Console.WriteLine(titulo.Uf);                                     // DF (UF code 20)
Console.WriteLine(titulo.UfCode);                                 // 20
Console.WriteLine(Cnh.Parse("026503064-61"));                     // 026503064-61
Console.WriteLine(Renavam.Parse("639884962"));                    // 00639884962 (legacy is padded)
```

### Plates and phones

```csharp
using BrDocs;

Placa legacy = Placa.Parse("ABC-1234");
Placa mercosul = legacy.ToMercosul();
Console.WriteLine(mercosul);                           // ABC1C34
Console.WriteLine(mercosul.IsMercosul);                // True

TelefoneBr phone = TelefoneBr.Parse("(11) 91234-5678");
Console.WriteLine(phone.Ddd);                          // 11
Console.WriteLine(phone.IsMobile);                     // True
Console.WriteLine(phone.ToE164());                     // +5511912345678

TelefoneBr sac = TelefoneBr.Parse("0800 123 4567");     // non-geographic numbers too
Console.WriteLine(sac.Kind);                           // NonGeographic
Console.WriteLine(sac.ToE164());                       // +558001234567
Console.WriteLine(TelefoneBr.Parse("0 21 11 91234-5678")); // (11) 91234-5678 (trunk + carrier code dropped)
Console.WriteLine(TelefoneBr.IsValid("11712345678"));  // False (invalid subscriber prefix)
```

### DF-e access keys (chave de acesso) and CNS

`ChaveAcesso` parses the 44-character key of NF-e (55), NFC-e (65), CT-e (57), CT-e OS (67) and
MDF-e (58): `cUF AAMM CNPJ/CPF mod serie nNF tpEmis cNF cDV`. The DV is mod 11 with weights 2–9
from the right (MOC 7.00, item 2.2.6.2); following NT Conjunta 2025.001 the issuer CNPJ may be
alphanumeric and every character counts as its code point minus 48. The issuer positions may
also hold a CPF padded with `000`; `TryGetCnpj`/`TryGetCpf` tell them apart. `Cns` validates the
Cartão Nacional de Saúde: definitive numbers start with 1 or 2, provisional ones with 7, 8 or 9.

```csharp
using BrDocs;

ChaveAcesso chave = ChaveAcesso.Parse("52060433009911002506550120000007800267301615"); // MOC 7.00 example
Console.WriteLine(chave);                      // 5206 0433 0099 1100 2506 5501 2000 0007 8002 6730 1615
Console.WriteLine(chave.Uf);                   // GO
Console.WriteLine(chave.Emissao.Year);         // 2006
Console.WriteLine(chave.Emissao.Month);        // 4
Console.WriteLine(chave.Modelo);               // Nfe
Console.WriteLine(chave.Serie);                // 12
Console.WriteLine(chave.Numero);               // 780
Console.WriteLine(chave.CheckDigit);           // 5

ChaveAcesso mdfe = ChaveAcesso.Parse("3126 0812 ABC3 4501 DE35 5800 2000 0048 2117 3019 2840");
Console.WriteLine(mdfe.Modelo);                // Mdfe
Console.WriteLine(mdfe.IsAlphanumeric);        // True
Console.WriteLine(mdfe.TryGetCnpj(out Cnpj emitente)); // True
Console.WriteLine(emitente);                   // 12.ABC.345/01DE-35

Cns cns = Cns.Parse("898765432109870");
Console.WriteLine(cns);                        // 898 7654 3210 9870
Console.WriteLine(cns.IsProvisional);          // True
Console.WriteLine(Cns.Parse("100 0000 0006 0018").IsDefinitive); // True
Console.WriteLine(Cns.IsValid("898765432109871")); // False
```

### Inscrição Estadual

An IE is only meaningful together with the UF that issued it, so every API takes a `Uf`. Each of
the 27 UFs uses its own SEFAZ algorithm and SINTEGRA presentation mask; `"N"` formats digits only
(keeping the `P` of a São Paulo rural producer). The literal `ISENTO` (case-insensitive) is accepted
by `Parse`/`TryParse` and exposed through `IsIsento`, but `IsValid` rejects it unless
`allowIsento: true` is passed.

```csharp
using BrDocs;

Console.WriteLine(InscricaoEstadual.IsValid("110.042.490.114", Uf.SP));  // True
Console.WriteLine(InscricaoEstadual.IsValid("110.042.490.114", Uf.MG));  // False

InscricaoEstadual ie = InscricaoEstadual.Parse("0623079040081", Uf.MG);
Console.WriteLine(ie);                                 // 062.307.904/0081
Console.WriteLine(ie.ToString("N"));                   // 0623079040081
Console.WriteLine(ie.Uf);                              // MG

InscricaoEstadual rural = InscricaoEstadual.Parse("P011004243002", Uf.SP);
Console.WriteLine(rural);                              // P-01100424.3/002

Console.WriteLine(InscricaoEstadual.IsValid("ISENTO", Uf.SP));                     // False
Console.WriteLine(InscricaoEstadual.IsValid("ISENTO", Uf.SP, allowIsento: true));  // True
InscricaoEstadual isento = InscricaoEstadual.Parse("ISENTO", Uf.SP);
Console.WriteLine(isento.IsIsento);                    // True
Console.WriteLine(isento);                             // ISENTO
```

The rules, their sources and the known limits of each UF are documented in the XML docs of
`InscricaoEstadual`. Integrations: `[InscricaoEstadual(UfProperty = nameof(Uf))]` (or
`[InscricaoEstadual(Uf.SP)]`), `MustBeInscricaoEstadual(x => x.Uf)` (or `MustBeInscricaoEstadual(Uf.SP)`)
and `InscricaoEstadualJsonConverter`, which writes an object with the UF:
`{"uf":"SP","numero":"110.042.490.114"}`.

## Boleto (FEBRABAN)

Parse either a 44-digit código de barras or a 47-digit linha digitável and convert both ways.
Field DVs use mod 10; the general DV uses mod 11 with `0`, `10` and `11` mapped to `1`.
Arrecadação/convênio codes always have a 44-digit código de barras (the 48-digit linha starts
with `8`). The general DV and all four field DVs use mod 10 when the third digit is `6` or `7`,
and mod 11 when it is `8` or `9`; the effective value is exposed when that digit is `6` or `8`.

```csharp
using BrDocs;

Boleto boleto = Boleto.Parse("10492.00650 61000.100042 00997.263900 9 89810000021403");
Console.WriteLine(boleto.BankCode);        // 104 (Caixa Econômica Federal)
Console.WriteLine(boleto.CurrencyCode);    // 9 (real)
Console.WriteLine(boleto.Amount);          // 214.03
Console.WriteLine(boleto.Barcode);         // 10499898100000214032006561000100040099726390
Console.WriteLine(Boleto.Parse(boleto.Barcode) == boleto); // True

Boleto created = Boleto.Create(104, 9, new DateOnly(2026, 6, 15), 123.45m, new string('1', 25));
Console.WriteLine(Boleto.IsValid(created.LinhaDigitavel)); // True

Arrecadacao conta = Arrecadacao.Parse("83860000005-0 09600019000-9 00080178230-9 00034306271-2");
Console.WriteLine(conta.Segment);          // 3
Console.WriteLine(conta.Value);            // 509.6
Console.WriteLine(conta.IsEffectiveValue); // True

// Non-throwing validation that says which field of the linha was mistyped.
BoletoError typo = Boleto.Validate("10492.00650 61000.100043 00997.263900 9 89810000021403");
Console.WriteLine(typo.Code);              // FieldCheckDigit
Console.WriteLine(typo.Field);             // 2
```

### The due-date factor reset

Boletos encode the due date as a 4-digit factor counted from 1997-10-07. Factor `9999` is
**2025-02-21**; the next day the cycle restarts at `1000` (**2025-02-22**), so a factor alone is
ambiguous. `Boleto.Encode(DateOnly)` writes the factor and `Boleto.Decode(factor, reference)` picks
the cycle whose date is nearest the reference within the `[-3000, +5500]` day window. `0000` means
"no due date". `Boleto.DueDate` uses today as the reference; `GetDueDate(reference)` resolves
against an explicit date, and `Generate(seed, reference)`/`Generate(rng, reference)` make
generated due dates deterministic.

```csharp
using BrDocs;

Console.WriteLine(Boleto.Decode(9999, new DateOnly(2025, 2, 21)).ToString("O")); // 2025-02-21
Console.WriteLine(Boleto.Decode(1000, new DateOnly(2025, 2, 22)).ToString("O")); // 2025-02-22
Console.WriteLine(Boleto.Decode(1001, new DateOnly(2025, 2, 23)).ToString("O")); // 2025-02-23
Console.WriteLine(Boleto.Encode(new DateOnly(2025, 2, 21)));       // 9999
Console.WriteLine(Boleto.Encode(new DateOnly(2025, 2, 22)));       // 1000
```

## Pix BR Code

Static codes carry the receiver's key. Dynamic codes carry a qualified DNS hostname and a charge
path. Their amount and txid come from the location response. If a dynamic BR Code contains those
fields, parsing preserves the original text and exposes the raw values through `Fields` while
`Amount` returns `null` and `Txid` returns `***`. Field 26 holds a nested merchant-account
template, 62 the additional data, and 63 the
CRC-16/CCITT-FALSE computed over the whole payload including `6304`. Merchant name and city
accept printable ASCII (the EMV "ans" format), and payment-system templates 50–99 inside field 62
(such as the `br.gov.bcb.brcode` version block some bank apps add) are parsed as nested templates;
`WithAdditionalDataTemplate` emits them.

```csharp
using BrDocs;

PixPayload payload = PixPayload
    .CreateStatic("123e4567-e12b-12d1-a456-426655440000", "Fulano de Tal", "BRASILIA")
    .WithAmount(100.50m)
    .WithTxid("PEDIDO123")
    .Build();

string brCode = payload.ToString();
Console.WriteLine(PixPayload.IsValid(brCode));            // True
PixPayload parsed = PixPayload.Parse(brCode);
Console.WriteLine(parsed.Key);                            // 123e4567-e12b-12d1-a456-426655440000
Console.WriteLine(parsed.Amount);                         // 100.50
Console.WriteLine(parsed.Crc);                            // 1A72
Console.WriteLine(parsed.IsStatic);                       // True

// The official BCB example also parses and validates.
PixPayload official = PixPayload.Parse(
    "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***63041D3D");
Console.WriteLine(official.Crc);                          // 1D3D

// TryParse/Validate report why a payload is invalid (code, character offset, message).
PixParseError pixError = PixPayload.Validate(
    "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***63041D3E");
Console.WriteLine(pixError.Code);                         // CrcMismatch
```

```csharp
using BrDocs;

PixPayload dynamic = PixPayload
    .CreateDynamic("pix.example.com/8b3da2f39a4140d1a91abd93113bd441", "Fulano de Tal", "BRASILIA")
    .SingleUse()
    .Build();
Console.WriteLine(dynamic.IsDynamic);   // True
Console.WriteLine(dynamic.IsSingleUse); // True
Console.WriteLine(PixPayload.IsValid(dynamic.ToString())); // True

// Over-long or non-ASCII names/cities throw by default; Truncate sanitizes and cuts them instead.
PixPayload longCity = PixPayload
    .CreateStatic("fulano@example.com", "Fulano de Tal", "SÃO JOSÉ DOS CAMPOS", PixTextPolicy.Truncate)
    .Build();
Console.WriteLine(longCity.City);       // SAO JOSE DOS CA
```

Pix keys are detected as CPF, CNPJ (including alphanumeric), e-mail, `+55` phone or EVP (UUID v4).
The two sample EVP values published in the Banco Central BR Code and DICT documents are also accepted.

```csharp
using BrDocs;

Console.WriteLine(PixKey.Detect("123e4567-e12b-12d1-a456-426655440000")); // Evp
Console.WriteLine(PixKey.Detect("12ABC34501DE35"));                      // Cnpj
Console.WriteLine(PixKey.IsValid("+5511912345678"));                     // True
Console.WriteLine(PixKey.IsValid("garbage key"));                        // False
```

A bare 11-digit string that is not a valid CPF is ambiguous with a local mobile number and is
rejected by `Normalize`/`CreateStatic` (just as `Detect` rejects it); make the phone intent
explicit with `+55`, local formatting or a country-code prefix.

### QR Code rendering

The core package has no QR dependency. `BrDocs.QrCode` is a complete ISO/IEC 18004 encoder
(byte/alphanumeric modes, versions 1–40, ECC L/M/Q/H, all eight masks, SVG and PNG output). PNG
output is limited to 8192 pixels per side.

```csharp
using BrDocs;
using BrDocs.QrCode;

PixPayload pix = PixPayload.Parse(
    "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***63041D3D");
string svg = pix.ToQrSvg();                 // standalone SVG document
QrCode qr = QrCode.Encode("https://example.com");
byte[] png = qr.ToPng();                    // PNG bytes
Console.WriteLine(svg.StartsWith("<svg", StringComparison.Ordinal)); // True
Console.WriteLine(png.Length > 0);          // True
```

## Validation integrations

### DataAnnotations

Attributes ship with pt-BR messages and overridable resources. All of them accept `null` as valid
and empty text as invalid; `[Cnpj(AllowAlphanumeric = true)]` opts into the new format and
`[TelefoneBr(MobileOnly = true)]` rejects fixed lines.

```csharp
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using BrDocs.DataAnnotations;

public sealed class Customer
{
    [Cpf]
    public string? Cpf { get; set; }

    [Cnpj(AllowAlphanumeric = true)]
    public string? Cnpj { get; set; }

    [TelefoneBr(MobileOnly = true)]
    public string? Phone { get; set; }
}

var customer = new Customer
{
    Cpf = "111.444.777-35",
    Cnpj = "12.ABC.345/01DE-35",
    Phone = "(11) 91234-5678",
};
var results = new List<ValidationResult>();
bool valid = Validator.TryValidateObject(customer, new ValidationContext(customer), results, true);
Console.WriteLine(valid); // True
```

Available attributes: `[Cpf]`, `[Cnpj]`, `[CpfOrCnpj]`, `[Cep]`, `[Pis]`, `[TituloEleitor]`,
`[Cnh]`, `[Renavam]`, `[Placa]`, `[TelefoneBr]`, `[PixKey]`, `[LinhaDigitavel]`, `[ChaveAcesso]`,
`[Cns]` and `[InscricaoEstadual]`. The UF of `[InscricaoEstadual]` is fixed (`[InscricaoEstadual(Uf.SP)]`) or read
from another property (`[InscricaoEstadual(UfProperty = nameof(Uf))]`, a `Uf` or a `"SP"` string); the
property is found through reflection, so the `UfProperty` setter is marked
`[RequiresUnreferencedCode]`, as `[Compare]` is.

### FluentValidation

```csharp
using BrDocs.FluentValidation;
using FluentValidation;

public sealed class CustomerValidator : AbstractValidator<Customer>
{
    public CustomerValidator()
    {
        RuleFor(x => x.Cpf).MustBeCpf();
        RuleFor(x => x.Cnpj).MustBeCnpj(allowAlphanumeric: true);
        RuleFor(x => x.Phone).MustBeTelefoneBr(mobileOnly: true);
    }
}

bool valid = new CustomerValidator().Validate(customer).IsValid; // customer from above
Console.WriteLine(valid); // True
```

Other extensions: `MustBeCpfOrCnpj`, `MustBeCep`, `MustBePis`, `MustBeTituloEleitor`, `MustBeCnh`,
`MustBeRenavam`, `MustBePlaca`, `MustBePixKey`, `MustBeLinhaDigitavel`, `MustBeChaveAcesso`,
`MustBeCns` and `MustBeInscricaoEstadual` (with a fixed `Uf`, or a selector returning `Uf?` or the UF
abbreviation).

### System.Text.Json

Converters normalize/format on serialization and accept both styles when deserializing. Reading a
bad value throws `JsonException`. Source-generated contexts work with `[JsonConverter(typeof(...))]`.

```csharp
using System.Text.Json;
using BrDocs;
using BrDocs.Json;

JsonSerializerOptions options = new JsonSerializerOptions().AddBrDocsConverters();
Cpf cpf = Cpf.Parse("111.444.777-35");
string json = JsonSerializer.Serialize(cpf, options);                  // "111.444.777-35"
Cpf back = JsonSerializer.Deserialize<Cpf>(json, options)!;            // same value
JsonSerializerOptions digits = new JsonSerializerOptions()
    .AddBrDocsConverters(BrDocsJsonOptions.DigitsOnly);
string digitsJson = JsonSerializer.Serialize(cpf, digits);             // "11144477735"
Console.WriteLine(back == cpf); // True
```

Converters exist for every value object, for `Boleto`, `Arrecadacao` and for `PixPayload`.

### Entity Framework Core

`AddBrDocsConventions()` maps every `Cpf`, `Cnpj`, `Cep`, `Pis`, `TituloEleitor`, `Cnh`, `Renavam`,
`Placa`, `TelefoneBr`, `Boleto`, `Arrecadacao`, `ChaveAcesso` and `Cns` property — nullable ones
included — to a non-Unicode text column with the digits-only form (`ToString("N")`; boletos and
arrecadação codes keep the 44-digit código de barras) and a per-document maximum length. The
`ValueConverter<T, string>` classes (`CpfValueConverter`, ...) are public for `HasConversion<T>()`.
`InscricaoEstadual` is not mapped, because a single column cannot carry its UF. EF Core 8 on
`net8.0`, EF Core 10 on `net10.0`; unlike the rest of BrDocs this package is not trimming/AOT
compatible, because EF Core is not.

```csharp
using BrDocs;
using BrDocs.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public sealed class Supplier
{
    public int Id { get; set; }
    public Cnpj Cnpj { get; set; }          // column: "12ABC34501DE35"
    public TelefoneBr? Phone { get; set; }  // column: NULL or "11912345678"
}

public sealed class SuppliersContext : DbContext
{
    public DbSet<Supplier> Suppliers => Set<Supplier>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        => configurationBuilder.AddBrDocsConventions();
}

var cnpjConverter = new CnpjValueConverter();
Console.WriteLine(cnpjConverter.ConvertToProvider(Cnpj.Parse("12.ABC.345/01DE-35"))); // 12ABC34501DE35
Console.WriteLine(cnpjConverter.ConvertFromProvider("12ABC34501DE35"));               // 12.ABC.345/01DE-35
```

### OpenAPI (.NET 10)

ASP.NET Core's OpenAPI generator reflects over the structs, so without help a `Cpf` is documented
as `{"type": "object", "properties": {"fiscalRegion": ...}}` (and as an untyped `{}` once the JSON
converters are registered). With `builder.Services.AddOpenApi(options => options.AddBrDocsSchemas())`
from `BrDocs.OpenApi`, supported document types become the strings their converters read and write:
`{"type": "string", "pattern": "^(\\d{3}\\.\\d{3}\\.\\d{3}-\\d{2}|\\d{11})$", "example": "529.982.247-25"}`.
The pattern accepts the formatted and the digits-only forms; check digits are still validated by
the parsers. See [src/BrDocs.OpenApi/README.md](src/BrDocs.OpenApi/README.md) and the sample API.

## Performance

`benchmarks/BrDocs.Benchmarks` contains BenchmarkDotNet classes with `[MemoryDiagnoser]` for
validation, parsing and formatting. Allocation tests report `0 B` for span-based
`IsValid`, `TryParse` and `TryFormat` on document structs and for `PixPayload.IsValid`.
`PixPayload.TryParse` allocates the typed field tree.

```shell
dotnet run -c Release --project benchmarks/BrDocs.Benchmarks -- --filter "*"
```

## Sample API

`samples/BrDocs.Samples.Api` is a minimal API using DataAnnotations, FluentValidation, JSON
converters and Pix QR generation; on `net10.0` it also serves its OpenAPI document at
`GET /openapi/v1.json` (with `BrDocs.OpenApi`). Run it with

```shell
dotnet run --project samples/BrDocs.Samples.Api -f net10.0
```

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). Changelog: [CHANGELOG.md](CHANGELOG.md).
Spec: [SPEC.md](SPEC.md). Audit: [SPEC-AUDIT.md](SPEC-AUDIT.md).

## License

MIT — Copyright (c) Hadagalberto Junior. See [LICENSE](LICENSE).
