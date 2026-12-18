# Changelog

All notable changes to this project are documented in this file. The format is based on
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.1.0] — 2026-12-18

First release published on NuGet: `BrDocs`, `BrDocs.DataAnnotations`, `BrDocs.FluentValidation`,
`BrDocs.Json`, `BrDocs.QrCode`, `BrDocs.EntityFrameworkCore` and `BrDocs.OpenApi`.

### Release workflow

- `release.yml` publishes with NuGet Trusted Publishing (GitHub OIDC, no stored API key). The
  push runs in a separate job in the `nuget` environment, which only `v*` tags can deploy to. It
  is still manual and gated as before: `publish` must be true and the run must be on a `v*` tag.
- The push step fails when nuget.org rejects a package. `--skip-duplicate` reports every 409 as
  "already exists", including a reserved ID; the step now checks that the version really exists.

### 2026-12 independent audit

- Pix validates EVP version and variant, qualified charge locations, and CRCs over UTF-8. Dynamic
  amount and txid come from the charge location. Original fields remain accessible and read-only.
- Diagnostics bound personal-document previews and omit Pix BR Code text by default. JSON
  converters report malformed Unicode as `JsonException`.
- Boleto due dates stay within `DateOnly` bounds. QR rendering avoids size overflow and streams
  PNG scanlines with an 8192-pixel side limit.
- CI runs on all branches. Documentation examples now cover satellite packages, local NuGet
  configuration and the TSE verification command with synthetic data.

### 2026-12 maintainer improvements

See [`docs/IMPROVEMENTS-2026-12.md`](docs/IMPROVEMENTS-2026-12.md) for the item-by-item status.

- **Fixed (Pix interoperability, P1-1):** merchant name and city (fields 59/60) accept every
  printable ASCII character (EMV "ans"), so payloads such as `LOJA X LTDA.` and `M&M DOCES` from
  real generators parse and build. Field 62 sub-fields 50–99 are decoded as nested
  payment-system templates (e.g. the BCB `62-50` `br.gov.bcb.brcode` template, 30 characters) and
  only sub-fields 01–09 keep the 25-character limit. Unreserved templates 80–99 accept any GUI.
  New `PixPayloadBuilder.WithAdditionalDataTemplate` and `PixTlv.CreateChildTemplate`.
- **Added:** `Uf` enum (IBGE codes) with `UfExtensions`.
- **Verified (P1-2):** the Título de Eleitor rule against 493,181 títulos of the TSE open-data
  candidate files (2024, 2022) with the opt-in `tools/VerifyTitulosTse` (aggregate counts only, in
  `docs/verification.md`). **Added** `CnhCheckDigitRule` and `Cnh.IsValid/TryParse` overloads,
  because no primary source settles the CNH "remainder 10" branch.
- **Added (P2-6):** `InscricaoEstadual` for the 27 UFs (SEFAZ/SINTEGRA algorithms, per-UF masks,
  `ISENTO`), `[InscricaoEstadual]`, `MustBeInscricaoEstadual` and `InscricaoEstadualJsonConverter`.
- **Added (P2-7):** `ChaveAcesso` (NF-e/NFC-e/CT-e/CT-e OS/MDF-e access keys, alphanumeric issuer
  CNPJ) with `ModeloDfe`, and `Cns` (Cartão Nacional de Saúde), with attributes, rules and JSON
  converters.
- **Changed (packaging, P1-3):** every package now ships a README and an icon and runs NuGet
  package validation; a manual `release.yml` is prepared (nothing is published on push; see the
  review follow-up below).
  The README explains how to build and consume the packages from source.
  The public API of every package is tracked with PublicApiAnalyzers (`PublicAPI.*.txt`).
  `Boleto.Generate()` and `PixPayloadBuilder.WithName(string)`/`WithCity(string)` are now explicit
  overloads instead of optional parameters (source compatible).
- **Fixed (docs, P2-4):** README sample/benchmark commands and several output comments were
  wrong; every C# block in both READMEs is now executed by the test suite.
- **Added (P2-5):** `PixPayload.TryParse(..., out PixParseError)` and `PixPayload.Validate`
  (`PixParseErrorCode`, position, message); `Boleto`/`Arrecadacao.TryParse(..., out BoletoError)`
  and `Validate` (`BoletoParseError`, failing field/block). `Parse` messages now state the reason.
  The sample API's `/pix/parse` returns an `error` object.
- **Added (P2-9):** `PixTextPolicy.Truncate` for `PixPayload.CreateStatic`/`CreateDynamic` and
  `WithName`/`WithCity`: sanitizes and cuts over-long merchant names (25) and cities (15), e.g.
  `"SÃO JOSÉ DOS CAMPOS"` → `"SAO JOSE DOS CA"`. `Strict` (the default) keeps throwing.
- **Added (P2-8):** `BrDocs.EntityFrameworkCore` (value converters storing digits only and
  `AddBrDocsConventions()`), `BrDocs.OpenApi` (`AddBrDocsSchemas()` string schemas for .NET 10
  OpenAPI documents) and a `TypeConverter` on every value object for `IConfiguration` binding.
- **Added (P3-11):** `TelefoneBr` accepts non-geographic numbers (`0800 123 4567`, `4004-0001`;
  `TelefoneBrKind.NonGeographic`) and normalizes the trunk prefix `0` and `0 + CSP + DDD`.
- **Changed (P3-12, LGPD):** `FormatException` messages for CPF, CNH, Título, PIS, RENAVAM, CNS
  and phones mask the value (`'529.***.***-26' is not a valid CPF.`); opt back in with
  `BrDocsOptions.IncludeValuesInExceptions`. JSON converter errors reuse the masked message.
- **CI (P3-10):** `format`, `aot-smoke` (Native AOT publish that fails on IL warnings) and
  `package-consumption` (README tests built against the packed nupkgs) jobs; macOS in the
  matrix; Dependabot for NuGet and GitHub Actions.

### 2026-12 review follow-up

- **Fixed (tests):** the local test suite no longer hangs when `BRDOCS_PACKAGES_DIR` is unset.
  `PackagingTests` read `dotnet pack` output to the end of the stream (and in the assert message
  even on success), and the MSBuild reuse nodes kept that pipe open. Child `dotnet` processes now
  run with `--disable-build-servers`, `-nodeReuse:false`, `UseSharedCompilation=false`,
  `MSBUILDDISABLENODEREUSE=1` and `DOTNET_CLI_USE_MSBUILD_SERVER=0`, through a runner that reads
  output asynchronously, waits for the child with a timeout and caps what it keeps.
- **Changed (release):** `release.yml` no longer publishes on a `v*` tag push. It runs only by
  manual dispatch; the default is a dry run (build, pack, test against the packed nupkgs, upload
  artifacts). It pushes to NuGet.org only with `publish: true` on a `v*` tag, and fails if
  `publish: true` is requested from a branch.
- **Fixed (docs):** the README no longer tells users to run `dotnet nuget add source` without
  `--configfile`, which changed their user-wide NuGet configuration. It now creates a project
  `nuget.config` with `dotnet new nugetconfig` and adds the local feed to it; CI runs those
  commands.
- **Changed (LGPD, P3-12 extended to Pix):** invalid Pix keys in `PixKey.Normalize` and
  `PixPayload.CreateStatic` are masked like CPFs (`'529.***.***-26' is not a valid Pix key ...`),
  and the JSON `PixPayloadJsonConverter` reports the parse reason instead of echoing the whole BR
  Code.

### Added

- **Core value objects** (`BrDocs`): `Cpf` (with `FiscalRegion`), `Cnpj` (numeric and the new
  alphanumeric format of IN RFB nº 2.229/2024, with `Root`, `Branch`, `IsAlphanumeric`,
  `IsHeadOffice`), `Cep` (Correios UF ranges), `Pis`, `TituloEleitor` (UF codes and the SP/MG
  remainder-zero rule), `Cnh` (decrement rule), `Renavam` (legacy 9-digit padding), `Placa`
  (legacy and Mercosul, `ToMercosul()`) and `TelefoneBr` (ANATEL DDD list, display and E.164).
- Every value object exposes `IsValid(ReadOnlySpan<char>)`, `TryParse(...)`, `Parse(string)`,
  formatted and digits-only `ToString()`, `TryFormat`, `ISpanFormattable`, `ISpanParsable<T>` and
  `Generate(Random?)` where a check digit exists. All parsing/formatting is culture-invariant and
  validation paths allocate nothing.
- **Payments** (`BrDocs`): FEBRABAN `Boleto` (44-digit barcode, 47-digit linha digitável, field and
  general check digits, bank/currency/amount/due-date extraction, `Boleto.Create`, due-date factor
  encoding/decoding with the 2025-02-22 cycle reset) and `Arrecadacao` (48-digit linha, per-block
  mod 10/mod 11 DVs, segment and effective value).
- **Pix BR Code** (`BrDocs`): nested-TLV encoder/decoder, static and dynamic builders, MCC/currency/
  country defaults, merchant field normalization, txid and amount rules, CRC16/CCITT-FALSE,
  `PixPayload.Parse` with full validation, and Pix key detection (CPF, CNPJ including alphanumeric,
  e-mail, phone, EVP).
- **QR Code** (`BrDocs.QrCode`): complete ISO/IEC 18004 encoder — byte and alphanumeric modes,
  versions 1–40, ECC L/M/Q/H, Reed–Solomon, interleaving, all eight masks with ISO penalty rules,
  format/version BCH codes, SVG and PNG output, plus `PixPayload.ToQrSvg()`.
- **Integrations**: `BrDocs.DataAnnotations` (12 attributes with pt-BR messages and overridable
  resources), `BrDocs.FluentValidation` (12 `IRuleBuilder` extensions), `BrDocs.Json` (converters for
  every document, formatted or digits-only output, source-gen friendly).
- **Documentation**: `README.md`, `README.pt-BR.md`, `CONTRIBUTING.md`, `SPEC-AUDIT.md` and a
  `BrDocs.ReadmeTests` project that compiles and runs every README sample.
- **Benchmarks** (`BrDocs.Benchmarks`): `[MemoryDiagnoser]` BenchmarkDotNet classes covering every
  `IsValid`, `TryParse`, `TryFormat` and `Parse` API.
- CI workflow building and testing on Ubuntu and Windows for net8.0 and net10.0 with warnings as
  errors, plus NuGet package artifacts.

### Fixed

- Allocation tests now use `GC.GetAllocatedBytesForCurrentThread` with thousands of warm-up and
  measured iterations, removing a cold-run flake caused by tiered compilation/foreign-thread
  allocations.
- Date-dependent Boleto tests normalize the local-midnight boundary with an explicit reference
  date and a one-day tolerance.

### Changed

- Repository line endings normalized to LF via `.gitattributes`; byte-exact artifacts are excluded
  from normalization. `.editorconfig` pins the formatter to LF.
