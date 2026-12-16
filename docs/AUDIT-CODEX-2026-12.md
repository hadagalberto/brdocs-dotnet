# Independent audit, December 2026

The audit used [SPEC.md](../SPEC.md) as the requirements baseline and reviewed the core
parsers and generators, payment validation, integrations, rendering, documentation, and CI.
Earlier reviews supplied context. This run used published examples and synthetic inputs.

## Findings

| ID | Severity | Location | Description | Fix | Test |
|---|---|---|---|---|---|
| A01 | Medium | `PixKey.IsEvp` | Any UUID-shaped value passed, including nil UUIDs and non-RFC variants. SPEC requires UUID v4 as well as the BCB payload vector. | Check version and variant. Retain the two exact v1 sample values published by BCB. | `Evp_checks_version_and_variant_except_for_the_published_BCB_vectors`, UUID property oracle, BCB BR Code fixture |
| A02 | High | `PixPayload.Amount`, `PixPayload.Txid` | The typed properties surfaced payment values from a dynamic BR Code. BCB directs readers to use the charge response for both. | Return `null` and `***` for dynamic codes. Preserve the embedded values in the raw fields and original text. | `Pix_amount_and_reference_label_are_ignored_for_dynamic_codes` |
| A03 | Medium | `PixLocation`, `PixPayload.CreateDynamic` | A character check accepted inputs without a DNS hostname or charge path, as well as userinfo, fragments, and non-HTTPS schemes passed to the builder. | Check the hostname and path and strip only the optional HTTPS prefix at build time. | `Pix_locations_require_a_dns_host_and_charge_path`, `Pix_location_preserves_https_path_and_query` |
| A04 | Medium | `Crc16`, `PixBrCode` | CRC used only the low byte of each UTF-16 code unit, so valid UTF-8 optional fields could fail and a low-byte checksum could pass. | Checksum the UTF-8 octets without allocating. Reject unpaired UTF-16 surrogates. | `Pix_crc_covers_utf8_bytes_in_the_language_field`, BCB static and dynamic CRC fixtures |
| A05 | Medium | `PixTlv`, `PixPayload` | The public read-only interfaces returned mutable lists. Creating a TLV could also produce duplicate IDs that parsing rejects, and construction eagerly enumerated children before checking their combined length. | Wrap lists in read-only views and enforce child ID uniqueness and the two-digit length while enumerating. | `Decoded_Pix_fields_cannot_be_mutated_after_crc_validation`, `Pix_template_creation_rejects_duplicate_child_ids`, `A_Pix_template_stops_reading_children_at_its_declared_limit` |
| A06 | Medium | `PixText` | A precomposed Latin accent outside Latin-1 failed strict normalization even when its decomposed spelling produced valid ASCII. | Map canonically decomposable letters in the Latin Extended ranges to their ASCII base. | `Pix_text_normalizes_canonically_equivalent_Latin_accents` |
| A07 | Medium | `DocumentText.Preview`, Pix diagnostics, `BrDocs.Json` | Masking copied a full large invalid identifier. Malformed short Pix text could enter diagnostics in full, including line breaks. Invalid locations could expose charge paths. | Use a bounded preview buffer and replace log line-breaking characters. Omit BR Code input by default and omit charge URLs in builder errors. | `Personal_document_error_does_not_copy_a_large_malformed_value`, `Invalid_Pix_text_cannot_disclose_a_short_key_or_create_a_new_log_line`, `Malformed_short_Pix_json_does_not_echo_its_value` |
| A08 | Medium | `Boleto.TryDecode` | A candidate near the end of the representable calendar could throw from the `Try` API. Far-future references also walked all historical cycles. | Limit candidate dates to `DateOnly` and start in the requested window. | `Boleto_decode_excludes_dates_beyond_DateOnly`, existing reset and window tests |
| A09 | Medium | `QrCode.Encode`, `QrDataEncoder` | Byte-mode UTF-8 had no ECI designator, malformed UTF-16 was silently replaced, and version selection could rescan oversized text repeatedly. | Add and budget the UTF-8 ECI segment for non-ASCII input. Reject malformed text and short-circuit beyond maximum version capacity. | `Non_ascii_text_carries_the_utf8_ECI_segment_and_reserves_its_bits`, existing DENSO capacity and full matrix oracles |
| A10 | Medium | `QrCode.ToSvg`, `QrCode.ToPng`, `PngWriter` | Extreme options overflowed signed dimensions. PNG also allocated an entire uncompressed raster before compression. | Use wide SVG arithmetic, cap PNG at 8192 pixels per side, and compress scanlines incrementally. | `Svg_dimensions_and_offsets_do_not_wrap`, `Png_rejects_unsafe_dimensions_before_creating_scanlines`, PNG pixel and chunk tests |
| A11 | Medium | `BrDocs.Json` | Malformed Unicode could propagate the reader's `InvalidOperationException` through custom converters. The IE converter copied unbounded values into errors. | Translate malformed text to `JsonException` after checking the token type and use bounded IE diagnostics. | `Unpaired_surrogates_are_reported_as_json_errors`, `A_large_malformed_IE_does_not_produce_an_unbounded_error` |
| A12 | Low | READMEs, `BrDocs.OpenApi`, `BrDocs.ReadmeTests` | The claimed invalid CEP default contradicted the structural validator. The allocation claim included Pix parsing, which materializes fields. The plate schema omitted its documented zero default. Satellite C# and local feed commands were absent from the executable example suite. | Correct both READMEs and the plate schema. Run satellite examples and exercise the local NuGet configuration, benchmark discovery, and synthetic TSE example. | `Plate_schema_accepts_the_documented_zero_default`, `AllocationTests`, `Readme_Comments_Match_Output`, `DocumentationCommandTests`, existing in-process API tests |
| A13 | Low | `ci.yml`, test runners | CI push coverage was limited to main. Property tests had an implicit random seed. The child runner kept an entire line before applying its capture limit and tests asserted wall-clock timing by default. | Run CI on all branches, cache dependencies, keep per-framework results, seed FsCheck, capture fixed-size chunks, and gate timing assertions behind `BRDOCS_PERF_ASSERTIONS=1`. Local test packaging uses restored dependencies. | `ChildProcessTests`, seeded `PropertyTests` and `PixPropertyTests`, build and test workflow |
| A14 | Low | `Directory.Build.targets` | MSBuild added the two public API baselines twice because PublicApiAnalyzers already registers them. The formatter warned on every package project. | Let the installed analyzer targets register the baseline files. | Evaluated MSBuild `AdditionalFiles`, warnings-as-errors build, formatter workspace verification |

## SPEC coverage

| Requirement | Evidence and result |
|---|---|
| Solution layout, dependencies, .NET 8 and .NET 10, deterministic package metadata | `BrDocs.sln`, shared build props, seven packages, API baseline analyzers, package validation and README/icon tests. The core has no runtime dependency. The Native AOT smoke is wired into Linux CI. |
| Span-based validation, readonly record structs, documented parsing and formatting, punctuation, invariant culture, generators | Checked per-type entry points and validation helpers. `AllocationTests`, `CultureInvarianceTests`, `ParsableHelpers`, fixed-seed properties and BenchmarkDotNet memory diagnosers cover the documented operations. A07 bounds memory on the throwing path. |
| CPF | Two mod-11 digits, repeated-digit rejection and ninth-digit fiscal region. `CpfTests` and the CPF property oracle cover arithmetic and mapping. |
| Numeric and alphanumeric CNPJ | The RFB example, two weighted sums using ASCII minus 48, ASCII case folding, branch/root, head office and numeric reserved sequences are covered in `CnpjTests`. |
| CEP | Eight-digit structure and formatting, plus Correios UF bounds and unknown ranges. Existing `CepTests` cover assignment boundaries and the structural all-zero default. |
| PIS/PASEP/NIT | Weighted mod-11 check digit, formatting and reserved sequence rejection in `PisTests` and the property oracle. |
| Título de Eleitor | Twelve digits, UF 01–28 and both SP/MG remainder-zero exceptions. Synthetic `TituloEleitorTests` and the offline verifier exercise these branches. |
| CNH | Eleven digits, both check digits and the SPEC decrement rule. `CnhTests` exercise both published-in-project interpretations and distinguishing synthetic examples. |
| RENAVAM | Nine-digit padding, 11-digit format and reverse-position weights covered by `RenavamTests` and the property oracle. |
| Placa | Legacy and Mercosul formats and A–J conversion covered in `PlacaTests`. A12 aligns the OpenAPI plate sentinel with existing behavior. |
| Telefone BR | Assigned ANATEL DDDs, local and international forms, mobile classification and E.164 output covered by `TelefoneBrTests`. |
| Boleto | 44/47-digit conversion, bank/currency/amount, four check digits, creation, 2025 reset and reference-date window covered in `BoletoTests` and A08. |
| Arrecadação | Product 8, 44/48-digit conversion, all block DVs and general DV, segment and amount interpretation covered in `ArrecadacaoTests`. |
| Pix BR Code | Static and dynamic BCB vectors, mandatory tags, nested 26/62/80–99, merchant format, key and txid, CRC, error positions, and exact re-encoding. A01–A07 cover the gaps above. |
| Separate QR package | Versions 1–40, ECC M and the other levels, all masks, byte/alphanumeric modes and SVG/PNG. The independent matrix sweep still covers the ASCII encoding. A09 and A10 cover Unicode and rendering boundaries. |
| DataAnnotations and FluentValidation | Validators, options and overridable pt-BR messages verified by their coverage suites. The package examples exercise real validation. |
| JSON and source generation | Converters for the document types with formatted/unformatted writing and existing source-generated test contexts. Stateful IE retains its UF. A07 and A11 exercise malformed and private input. |
| Quality and packaging | CI builds with warnings as errors, checks formatting, runs both TFMs on Ubuntu, Windows and macOS, checks Native AOT on Linux, and verifies packed packages in a separate consumption job. No public API signatures, release workflows, database schemas, or formats changed. |

## Suspected issues and remaining limitations

- **CNH and state registrations.** The available CONTRAN material specifies the document layout.
  It does not independently settle the CNH weights. TO's legacy nine-digit IE and the GO range
  exception have the source limitations documented in the prior audit. This round used synthetic
  vectors and did not repeat the historical TSE dataset check.
- **Pix interoperability.** Validation covers BR Code syntax and the local rules described by
  SPEC. It does not resolve charge locations or verify account ownership, token entropy or PSP
  certificates. The documented optional EMV fields preserved verbatim still have no full semantic
  validation. The library retains compatibility with existing optional-template encodings and
  the two BCB EVP examples. TLV lengths are measured in UTF-16 code units. Supplementary-plane
  Unicode interoperability in optional data could not be confirmed against an independent wallet.
- **Resource bounds.** Document parsers have bounded scratch storage and accept arbitrary runs of
  documented separators, so separator-heavy inputs can still require a linear scan. The new PNG
  size limit is a renderer limit. SVG keeps the requested quiet zone using wide dimensions.
- **Example coverage.** The sample API is tested via ASP.NET Core TestServer. The install examples
  exercise local config and package references, with consumption from packed nupkgs covered
  separately. Benchmark discovery runs without executing timing benchmarks. The TSE command
  exercises `--file` with synthetic data. The real download and clone commands require external
  services and were not invoked by tests.

## Validation

- Windows Release build with warnings as errors and formatting verification passed.
- The full source suite passed 8,416 cases with zero failures or skips: 4,189 on .NET 8 and 4,227 on
  .NET 10. All seven packages packed locally. The README suite also passed all 83 cases against the
  local packages. Restored asset metadata confirmed that BrDocs and BrDocs.OpenApi were packages.
- The managed smoke app passed nine checks.
- Both GitHub Actions runs for audit commit `cb2467f` passed all six jobs. Build, pack, and tests
  passed on Ubuntu, Windows, and macOS. Formatting, Native AOT, and package consumption passed on
  Ubuntu. [Push run](https://github.com/hadagalberto/brdocs-dotnet/actions/runs/47687602307) ·
  [Pull request run](https://github.com/hadagalberto/brdocs-dotnet/actions/runs/47687606932)

## References

- [BCB Manual de Padrões para Iniciação do Pix, §§2.5–2.7](https://www.bcb.gov.br/content/estabilidadefinanceira/pix/Regulamento_Pix/II_ManualdePadroesparaIniciacaodoPix.pdf)
- [BCB Manual de Segurança do SFN, vol. II, §4](https://www.bcb.gov.br/content/estabilidadefinanceira/cedsfn/Manual%20de%20Seguran%C3%A7a%20do%20SFN%20-%20Vol.II%20-%20v6.01.pdf) and [DICT API](https://www.bcb.gov.br/content/estabilidadefinanceira/pix/API-DICT.html)
- [RFC 9562, UUIDs](https://www.rfc-editor.org/rfc/rfc9562.html), [RFC 3986, URI syntax](https://www.rfc-editor.org/rfc/rfc3986.html), [RFC 1123, hostnames](https://www.rfc-editor.org/rfc/rfc1123.html), and [RFC 8259, JSON](https://www.rfc-editor.org/rfc/rfc8259.html)
- [EMVCo Merchant-Presented Mode Specification](https://www.emvco.com/documents-search/?post_id=12643&type=specifications) and [Unicode UAX #15](https://unicode.org/reports/tr15/)
- [FEBRABAN Convenção da Cobrança, Anexo VI](https://cmsarquivos.febraban.org.br/Arquivos/documentos/PDF/Conven%C3%A7%C3%A3o%20da%20Cobran%C3%A7a%20-%2005_02_2021_f.pdf) and [FEBRABAN layout specifications](https://portal.febraban.org.br/pagina/3425/33/pt-br/layout-febraban)
- [DENSO WAVE QR Code capacity tables](https://www.qrcode.com/en/about/version.html), [Nayuki QR Code generator](https://github.com/nayuki/QR-Code-generator), and [W3C PNG specification](https://www.w3.org/TR/png/)
- [Microsoft Utf8JsonReader.GetString contract](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.utf8jsonreader.getstring?view=net-10.0)
